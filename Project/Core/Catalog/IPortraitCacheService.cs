namespace App.Core.Catalog;

public record PortraitFetchResult(
    bool Success,
    string CharacterId,
    string Variant,
    string SourceUrl,
    string? LocalFilePath,
    bool FromCache,
    long FileSizeBytes,
    string? ContentType,
    string? ErrorMessage = null
);

public record CachedPortraitEntry(
    string CharacterId,
    string Variant,
    string SourceUrl,
    string LocalFilePath,
    string ContentType,
    long FileSizeBytes,
    DateTime CachedAtUtc
);

public record PortraitCacheStats(
    string CacheDirectory,
    int CachedFilesCount,
    long TotalSizeBytes,
    int CacheHits,
    int ServerDownloads
);

public interface IPortraitCacheService
{
    string CacheDirectory { get; }

    PortraitFetchResult GetOrDownloadPortrait(
        string characterId,
        string imageUrl,
        string variant = "portrait",
        bool forceRefresh = false);

    string? GetCachedPortraitPath(string characterId, string variant = "portrait");

    bool HasCachedPortrait(string characterId, string variant = "portrait");

    IReadOnlyList<CachedPortraitEntry> ListCachedPortraits();

    PortraitCacheStats GetStats();

    int ClearCache(string? characterId = null);
}
