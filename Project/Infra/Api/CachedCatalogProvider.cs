using System.Text.Encodings.Web;
using System.Text.Json;
using App.Core.Catalog;
using App.Infra.Data;

namespace App.Infra.Api;

public class CachedCatalogProvider : ICharacterCatalogProvider
{
    private const string IdsCacheFileName = "characters_list.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly ICharacterCatalogProvider _inner;
    private readonly ICharacterJsonParser _parser;
    private readonly IPortraitCacheService? _portraitCache;
    private readonly string _cacheDirectory;
    private readonly object _sync = new();

    public string CacheDirectory => _cacheDirectory;
    public int CacheHits { get; private set; }
    public int ServerRequests { get; private set; }

    public CachedCatalogProvider(
        ICharacterCatalogProvider inner,
        string? cacheDirectory = null,
        IPortraitCacheService? portraitCache = null,
        ICharacterJsonParser? parser = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cacheDirectory = Path.GetFullPath(
            string.IsNullOrWhiteSpace(cacheDirectory)
                ? AppStoragePaths.CreateDefault().CatalogCacheDirectory
                : cacheDirectory);
        _portraitCache = portraitCache;
        _parser = parser ?? new GenshinCharacterJsonParser();
    }

    public IReadOnlyList<string> GetAvailableIds()
    {
        var listFile = Path.Combine(_cacheDirectory, IdsCacheFileName);
        lock (_sync)
        {
            if (File.Exists(listFile))
            {
                try
                {
                    var cachedJson = File.ReadAllText(listFile);
                    if (!string.IsNullOrWhiteSpace(cachedJson))
                    {
                        var cachedIds = _parser.ParseCharacterIds(cachedJson);
                        if (cachedIds.Count > 0)
                        {
                            CacheHits++;
                            return cachedIds;
                        }
                    }
                }
                catch
                {
                }
            }
        }

        ServerRequests++;
        var ids = _inner.GetAvailableIds();
        if (ids.Count > 0)
        {
            lock (_sync)
            {
                Directory.CreateDirectory(_cacheDirectory);
                File.WriteAllText(listFile, JsonSerializer.Serialize(ids, JsonOptions));
            }
        }

        return ids;
    }

    public string? GetRawCharacterJson(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var slug = SanitizeId(id);
        var charFile = Path.Combine(_cacheDirectory, $"{slug}.json");

        lock (_sync)
        {
            if (File.Exists(charFile))
            {
                var cached = File.ReadAllText(charFile);
                if (!string.IsNullOrWhiteSpace(cached))
                {
                    CacheHits++;
                    return cached;
                }
            }
        }

        ServerRequests++;
        var rawJson = _inner.GetRawCharacterJson(slug);
        if (!string.IsNullOrWhiteSpace(rawJson))
        {
            lock (_sync)
            {
                Directory.CreateDirectory(_cacheDirectory);
                File.WriteAllText(charFile, rawJson);
            }
        }

        return rawJson;
    }

    public CatalogCharacterModel? GetCharacter(string id)
    {
        var json = GetRawCharacterJson(id);
        if (string.IsNullOrWhiteSpace(json))
            return null;

        var model = _parser.ParseCharacter(json, id.Trim().ToLowerInvariant());
        if (_portraitCache != null)
        {
            model.LocalPortraitPath = _portraitCache.GetCachedPortraitPath(model.Id, "portrait");
        }
        return model;
    }

    public IReadOnlyList<CatalogCharacterModel> GetAllCharacters()
    {
        var ids = GetAvailableIds();
        var results = new List<CatalogCharacterModel>();
        foreach (var id in ids.Take(10))
        {
            var c = GetCharacter(id);
            if (c != null)
                results.Add(c);
        }
        return results;
    }

    public int GetCachedJsonCount()
    {
        if (!Directory.Exists(_cacheDirectory))
            return 0;

        return Directory.GetFiles(_cacheDirectory, "*.json")
            .Count(f => !string.Equals(Path.GetFileName(f), IdsCacheFileName, StringComparison.OrdinalIgnoreCase));
    }

    public int ClearCatalogCache()
    {
        lock (_sync)
        {
            if (!Directory.Exists(_cacheDirectory))
                return 0;

            int removed = 0;
            foreach (var file in Directory.GetFiles(_cacheDirectory, "*.json"))
            {
                File.Delete(file);
                removed++;
            }
            return removed;
        }
    }

    private static string SanitizeId(string id)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(id.Trim().ToLowerInvariant()
            .Select(ch => ch == ' ' ? '-' : (invalid.Contains(ch) ? '_' : ch))
            .ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "unknown" : cleaned;
    }
}
