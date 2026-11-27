using System.Text.Encodings.Web;
using System.Text.Json;
using App.Core.Catalog;
using App.Infra.Data;

namespace App.Infra.Api;

public class LocalPortraitCacheService : IPortraitCacheService
{
    private const string IndexFileName = "portraits_index.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly string[] KnownImageExtensions = [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp", ".svg"];

    private readonly string _cacheDirectory;
    private readonly string _indexFilePath;
    private readonly HttpClient _httpClient;
    private readonly TimeSpan? _cacheTtl;
    private readonly object _sync = new();

    private Dictionary<string, CachedPortraitEntry> _index;
    private int _cacheHits;
    private int _serverDownloads;

    public string CacheDirectory => _cacheDirectory;

    public LocalPortraitCacheService(
        string? cacheDirectory = null,
        HttpClient? httpClient = null,
        TimeSpan? cacheTtl = null)
    {
        _cacheDirectory = Path.GetFullPath(
            string.IsNullOrWhiteSpace(cacheDirectory)
                ? AppStoragePaths.CreateDefault().PortraitsCacheDirectory
                : cacheDirectory);

        _indexFilePath = Path.Combine(_cacheDirectory, IndexFileName);
        _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        _cacheTtl = cacheTtl;
        _index = LoadIndex();
    }

    public PortraitFetchResult GetOrDownloadPortrait(
        string characterId,
        string imageUrl,
        string variant = "portrait",
        bool forceRefresh = false)
    {
        if (string.IsNullOrWhiteSpace(characterId))
        {
            return new PortraitFetchResult(false, string.Empty, variant, imageUrl ?? string.Empty, null, false, 0, null,
                "Ідентифікатор персонажа не може бути порожнім.");
        }

        var slug = SanitizeSegment(characterId);
        var normalizedVariant = string.IsNullOrWhiteSpace(variant) ? "portrait" : SanitizeSegment(variant);
        var key = BuildKey(slug, normalizedVariant);

        lock (_sync)
        {
            if (!forceRefresh)
            {
                var cached = TryResolveValidCachedEntry(key, slug, normalizedVariant);
                if (cached != null)
                {
                    _cacheHits++;
                    return new PortraitFetchResult(
                        Success: true,
                        CharacterId: slug,
                        Variant: normalizedVariant,
                        SourceUrl: cached.SourceUrl,
                        LocalFilePath: cached.LocalFilePath,
                        FromCache: true,
                        FileSizeBytes: cached.FileSizeBytes,
                        ContentType: cached.ContentType
                    );
                }
            }
        }

        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return new PortraitFetchResult(false, slug, normalizedVariant, string.Empty, null, false, 0, null,
                "URL або шлях до графіки не вказано.");
        }

        var trimmedSource = imageUrl.Trim();
        if (TryResolveLocalSourceFile(trimmedSource, out var localSourcePath))
        {
            return CacheFromLocalFile(key, slug, normalizedVariant, trimmedSource, localSourcePath);
        }

        if (!Uri.TryCreate(trimmedSource, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return new PortraitFetchResult(false, slug, normalizedVariant, trimmedSource, null, false, 0, null,
                $"Некоректний URL або відсутній локальний файл: '{trimmedSource}'.");
        }

        try
        {
            using var response = _httpClient.GetAsync(uri).GetAwaiter().GetResult();
            if (!response.IsSuccessStatusCode)
            {
                return new PortraitFetchResult(
                    Success: false,
                    CharacterId: slug,
                    Variant: normalizedVariant,
                    SourceUrl: trimmedSource,
                    LocalFilePath: null,
                    FromCache: false,
                    FileSizeBytes: 0,
                    ContentType: response.Content.Headers.ContentType?.MediaType,
                    ErrorMessage: $"Сервер повернув HTTP {(int)response.StatusCode} ({response.ReasonPhrase ?? "Error"})."
                );
            }

            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            if (contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase))
            {
                return new PortraitFetchResult(
                    Success: false,
                    CharacterId: slug,
                    Variant: normalizedVariant,
                    SourceUrl: trimmedSource,
                    LocalFilePath: null,
                    FromCache: false,
                    FileSizeBytes: 0,
                    ContentType: contentType,
                    ErrorMessage: "Сервер повернув HTML замість зображення."
                );
            }

            var bytes = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
            if (bytes.Length == 0)
            {
                return new PortraitFetchResult(
                    Success: false,
                    CharacterId: slug,
                    Variant: normalizedVariant,
                    SourceUrl: trimmedSource,
                    LocalFilePath: null,
                    FromCache: false,
                    FileSizeBytes: 0,
                    ContentType: contentType,
                    ErrorMessage: "Отримано порожній файл зображення."
                );
            }

            var ext = ResolveExtension(contentType, uri);
            return SaveBytesToCache(key, slug, normalizedVariant, trimmedSource, contentType, ext, bytes);
        }
        catch (Exception ex)
        {
            return new PortraitFetchResult(
                Success: false,
                CharacterId: slug,
                Variant: normalizedVariant,
                SourceUrl: trimmedSource,
                LocalFilePath: null,
                FromCache: false,
                FileSizeBytes: 0,
                ContentType: null,
                ErrorMessage: $"Помилка завантаження портрета: {ex.Message}"
            );
        }
    }

    public string? GetCachedPortraitPath(string characterId, string variant = "portrait")
    {
        if (string.IsNullOrWhiteSpace(characterId))
            return null;

        var slug = SanitizeSegment(characterId);
        var normalizedVariant = string.IsNullOrWhiteSpace(variant) ? "portrait" : SanitizeSegment(variant);
        var key = BuildKey(slug, normalizedVariant);

        lock (_sync)
        {
            return TryResolveValidCachedEntry(key, slug, normalizedVariant)?.LocalFilePath;
        }
    }

    public bool HasCachedPortrait(string characterId, string variant = "portrait")
    {
        return GetCachedPortraitPath(characterId, variant) != null;
    }

    public IReadOnlyList<CachedPortraitEntry> ListCachedPortraits()
    {
        lock (_sync)
        {
            var valid = new List<CachedPortraitEntry>();
            var staleKeys = new List<string>();

            foreach (var kvp in _index)
            {
                if (File.Exists(kvp.Value.LocalFilePath) && new FileInfo(kvp.Value.LocalFilePath).Length > 0)
                {
                    valid.Add(kvp.Value);
                }
                else
                {
                    staleKeys.Add(kvp.Key);
                }
            }

            if (staleKeys.Count > 0)
            {
                foreach (var k in staleKeys)
                    _index.Remove(k);
                PersistIndex();
            }

            return valid.OrderBy(e => e.CharacterId).ThenBy(e => e.Variant).ToList();
        }
    }

    public PortraitCacheStats GetStats()
    {
        lock (_sync)
        {
            var items = _index.Values.Where(e => File.Exists(e.LocalFilePath)).ToList();
            return new PortraitCacheStats(
                CacheDirectory: _cacheDirectory,
                CachedFilesCount: items.Count,
                TotalSizeBytes: items.Sum(i => new FileInfo(i.LocalFilePath).Length),
                CacheHits: _cacheHits,
                ServerDownloads: _serverDownloads
            );
        }
    }

    public int ClearCache(string? characterId = null)
    {
        lock (_sync)
        {
            int removed = 0;
            var targetSlug = string.IsNullOrWhiteSpace(characterId) ? null : SanitizeSegment(characterId);

            var keysToRemove = _index
                .Where(kvp => targetSlug == null || string.Equals(kvp.Value.CharacterId, targetSlug, StringComparison.OrdinalIgnoreCase))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in keysToRemove)
            {
                var entry = _index[key];
                if (File.Exists(entry.LocalFilePath))
                {
                    File.Delete(entry.LocalFilePath);
                    removed++;
                }
                _index.Remove(key);
            }

            if (targetSlug == null && Directory.Exists(_cacheDirectory))
            {
                foreach (var file in Directory.GetFiles(_cacheDirectory))
                {
                    if (string.Equals(Path.GetFileName(file), IndexFileName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    File.Delete(file);
                    removed++;
                }
            }

            PersistIndex();
            return removed;
        }
    }

    private PortraitFetchResult CacheFromLocalFile(
        string key,
        string slug,
        string variant,
        string sourceUrl,
        string localSourcePath)
    {
        try
        {
            var bytes = File.ReadAllBytes(localSourcePath);
            if (bytes.Length == 0)
            {
                return new PortraitFetchResult(false, slug, variant, sourceUrl, null, false, 0, null,
                    "Локальний файл зображення порожній.");
            }

            var ext = Path.GetExtension(localSourcePath).ToLowerInvariant();
            if (!KnownImageExtensions.Contains(ext))
                ext = ".png";

            var contentType = ExtensionToContentType(ext);
            return SaveBytesToCache(key, slug, variant, sourceUrl, contentType, ext, bytes);
        }
        catch (Exception ex)
        {
            return new PortraitFetchResult(false, slug, variant, sourceUrl, null, false, 0, null,
                $"Помилка читання локального файлу: {ex.Message}");
        }
    }

    private PortraitFetchResult SaveBytesToCache(
        string key,
        string slug,
        string variant,
        string sourceUrl,
        string contentType,
        string ext,
        byte[] bytes)
    {
        lock (_sync)
        {
            Directory.CreateDirectory(_cacheDirectory);

            if (_index.TryGetValue(key, out var previous) &&
                !string.Equals(Path.GetExtension(previous.LocalFilePath), ext, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(previous.LocalFilePath))
            {
                File.Delete(previous.LocalFilePath);
            }

            var targetFileName = $"{slug}_{variant}{ext}";
            var targetPath = Path.Combine(_cacheDirectory, targetFileName);
            File.WriteAllBytes(targetPath, bytes);

            var entry = new CachedPortraitEntry(
                CharacterId: slug,
                Variant: variant,
                SourceUrl: sourceUrl,
                LocalFilePath: targetPath,
                ContentType: contentType,
                FileSizeBytes: bytes.LongLength,
                CachedAtUtc: DateTime.UtcNow
            );

            _index[key] = entry;
            _serverDownloads++;
            PersistIndex();

            return new PortraitFetchResult(
                Success: true,
                CharacterId: slug,
                Variant: variant,
                SourceUrl: sourceUrl,
                LocalFilePath: targetPath,
                FromCache: false,
                FileSizeBytes: bytes.LongLength,
                ContentType: contentType
            );
        }
    }

    private CachedPortraitEntry? TryResolveValidCachedEntry(string key, string slug, string variant)
    {
        if (_index.TryGetValue(key, out var entry))
        {
            if (File.Exists(entry.LocalFilePath))
            {
                var info = new FileInfo(entry.LocalFilePath);
                if (info.Length > 0 && !IsExpired(entry.CachedAtUtc))
                {
                    if (entry.FileSizeBytes != info.Length)
                    {
                        entry = entry with { FileSizeBytes = info.Length };
                        _index[key] = entry;
                        PersistIndex();
                    }
                    return entry;
                }
            }

            _index.Remove(key);
            PersistIndex();
        }

        if (Directory.Exists(_cacheDirectory))
        {
            var match = Directory.GetFiles(_cacheDirectory, $"{slug}_{variant}.*")
                .FirstOrDefault(f => new FileInfo(f).Length > 0);
            if (match != null)
            {
                var info = new FileInfo(match);
                if (!IsExpired(info.LastWriteTimeUtc))
                {
                    var recovered = new CachedPortraitEntry(
                        CharacterId: slug,
                        Variant: variant,
                        SourceUrl: string.Empty,
                        LocalFilePath: match,
                        ContentType: ExtensionToContentType(Path.GetExtension(match)),
                        FileSizeBytes: info.Length,
                        CachedAtUtc: info.LastWriteTimeUtc
                    );
                    _index[key] = recovered;
                    PersistIndex();
                    return recovered;
                }
            }
        }

        return null;
    }

    private bool IsExpired(DateTime cachedAtUtc)
    {
        return _cacheTtl.HasValue && DateTime.UtcNow - cachedAtUtc > _cacheTtl.Value;
    }

    private Dictionary<string, CachedPortraitEntry> LoadIndex()
    {
        if (!File.Exists(_indexFilePath))
            return new Dictionary<string, CachedPortraitEntry>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var json = File.ReadAllText(_indexFilePath);
            var list = JsonSerializer.Deserialize<List<CachedPortraitEntry>>(json, JsonOptions) ?? [];
            return list
                .Where(e => !string.IsNullOrWhiteSpace(e.CharacterId) && !string.IsNullOrWhiteSpace(e.LocalFilePath))
                .ToDictionary(
                    e => BuildKey(e.CharacterId, e.Variant),
                    e => e,
                    StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            return new Dictionary<string, CachedPortraitEntry>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private void PersistIndex()
    {
        Directory.CreateDirectory(_cacheDirectory);
        var entries = _index.Values.OrderBy(e => e.CharacterId).ThenBy(e => e.Variant).ToList();
        var json = JsonSerializer.Serialize(entries, JsonOptions);
        File.WriteAllText(_indexFilePath, json);
    }

    private static bool TryResolveLocalSourceFile(string source, out string localPath)
    {
        if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && uri.IsFile)
        {
            localPath = uri.LocalPath;
            return File.Exists(localPath);
        }

        if (File.Exists(source))
        {
            localPath = Path.GetFullPath(source);
            return true;
        }

        localPath = string.Empty;
        return false;
    }

    private static string ResolveExtension(string contentType, Uri uri)
    {
        var ct = contentType.ToLowerInvariant();
        if (ct.Contains("png")) return ".png";
        if (ct.Contains("webp")) return ".webp";
        if (ct.Contains("jpeg") || ct.Contains("jpg")) return ".jpg";
        if (ct.Contains("gif")) return ".gif";
        if (ct.Contains("svg")) return ".svg";

        var urlExt = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
        return KnownImageExtensions.Contains(urlExt) ? urlExt : ".png";
    }

    private static string ExtensionToContentType(string ext) => ext.ToLowerInvariant() switch
    {
        ".webp" => "image/webp",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".svg" => "image/svg+xml",
        ".bmp" => "image/bmp",
        _ => "image/png"
    };

    private static string BuildKey(string slug, string variant) => $"{slug}:{variant}";

    private static string SanitizeSegment(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.Trim().ToLowerInvariant()
            .Select(ch => ch == ' ' ? '-' : (invalid.Contains(ch) || ch == ':' || ch == '/' || ch == '\\' ? '_' : ch))
            .ToArray();
        var result = new string(chars).Trim('_');
        return string.IsNullOrWhiteSpace(result) ? "unknown" : result;
    }
}
