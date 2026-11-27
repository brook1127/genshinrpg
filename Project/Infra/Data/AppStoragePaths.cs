namespace App.Infra.Data;

public class AppStoragePaths
{
    public const string DefaultAppFolderName = "GenshinApp";

    public string BaseDirectory { get; }
    public string RepositoryFilePath { get; }
    public string CacheDirectory { get; }
    public string CatalogCacheDirectory { get; }
    public string PortraitsCacheDirectory { get; }

    private AppStoragePaths(string baseDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
        BaseDirectory = Path.GetFullPath(baseDirectory);
        RepositoryFilePath = Path.Combine(BaseDirectory, "repository.json");
        CacheDirectory = Path.Combine(BaseDirectory, "cache");
        CatalogCacheDirectory = Path.Combine(CacheDirectory, "catalog");
        PortraitsCacheDirectory = Path.Combine(CacheDirectory, "portraits");
    }

    public static AppStoragePaths CreateDefault(string appFolderName = DefaultAppFolderName)
    {
        return new AppStoragePaths(ResolveDefaultBaseDirectory(appFolderName));
    }

    public static AppStoragePaths FromDirectory(string baseDirectory)
    {
        return new AppStoragePaths(baseDirectory);
    }

    public static string ResolveDefaultBaseDirectory(string appFolderName = DefaultAppFolderName)
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(localAppData))
        {
            return Path.Combine(localAppData, appFolderName);
        }

        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            return Path.Combine(userProfile, $".{appFolderName.ToLowerInvariant()}");
        }

        return Path.Combine(AppContext.BaseDirectory, "data");
    }

    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(BaseDirectory);
        Directory.CreateDirectory(CatalogCacheDirectory);
        Directory.CreateDirectory(PortraitsCacheDirectory);
    }
}
