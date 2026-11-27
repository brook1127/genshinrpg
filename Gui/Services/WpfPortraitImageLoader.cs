using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using App.Core.Catalog;

namespace Genshin.Gui.Services;

public enum PortraitSourceKind
{
    LocalCache,
    EmbeddedFallback
}

public sealed record PortraitResolution(
    ImageSource? Image,
    string ResolvedSource,
    PortraitSourceKind SourceKind,
    string BadgeText
);

public interface IPortraitImageLoader
{
    PortraitResolution ResolvePortrait(
        string characterIdOrName,
        string? explicitLocalPath = null,
        IPortraitCacheService? cacheService = null);
}

public sealed class WpfPortraitImageLoader : IPortraitImageLoader
{
    private static readonly Dictionary<string, string> FallbackSlugMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["diluc"] = "diluc",
        ["raiden"] = "raiden",
        ["raiden shogun"] = "raiden",
        ["zhongli"] = "zhongli",
        ["barbara"] = "barbara",
        ["kaeya"] = "kaeya",
        ["жрець форайс"] = "priest_forais",
        ["вор ярнам"] = "thief_yharnam",
        ["лучник лордран"] = "archer_lordran",
        ["слідопит орін"] = "ranger_orin",
        ["вартовий грім"] = "guardian_grim",
        ["печерний троль"] = "cave_troll"
    };

    public PortraitResolution ResolvePortrait(
        string characterIdOrName,
        string? explicitLocalPath = null,
        IPortraitCacheService? cacheService = null)
    {
        var candidatePath = !string.IsNullOrWhiteSpace(explicitLocalPath) && File.Exists(explicitLocalPath)
            ? explicitLocalPath
            : cacheService?.GetCachedPortraitPath(characterIdOrName, "portrait");

        if (!string.IsNullOrWhiteSpace(candidatePath) && File.Exists(candidatePath))
        {
            var diskImage = TryLoadDiskBitmap(candidatePath);
            if (diskImage != null)
            {
                return new PortraitResolution(
                    Image: diskImage,
                    ResolvedSource: candidatePath,
                    SourceKind: PortraitSourceKind.LocalCache,
                    BadgeText: "Локальний кеш"
                );
            }
        }

        var slug = ResolveFallbackSlug(characterIdOrName);
        var packUri = $"pack://application:,,,/GenshinGui;component/Assets/Portraits/{slug}.png";
        var embeddedImage = TryLoadPackBitmap(packUri);

        return new PortraitResolution(
            Image: embeddedImage,
            ResolvedSource: packUri,
            SourceKind: PortraitSourceKind.EmbeddedFallback,
            BadgeText: "Офлайн-портрет"
        );
    }

    public static string ResolveFallbackSlug(string? idOrName)
    {
        if (string.IsNullOrWhiteSpace(idOrName))
            return "default";

        var trimmed = idOrName.Trim();
        if (FallbackSlugMap.TryGetValue(trimmed, out var mapped))
            return mapped;

        return "default";
    }

    private static BitmapImage? TryLoadDiskBitmap(string filePath)
    {
        try
        {
            var bytes = File.ReadAllBytes(filePath);
            if (bytes.Length == 0) return null;

            using var stream = new MemoryStream(bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = stream;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static BitmapImage? TryLoadPackBitmap(string packUri)
    {
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(packUri, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }
}
