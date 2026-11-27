using System.Collections;
using System.Reflection;
using System.Resources;
using App.Core.Catalog;
using App.Infra.Api;
using App.Infra.Data;
using App.Infra.Session;
using Genshin.Gui;

namespace Tests.Deployment;

public class ReleaseDeploymentTests
{
    [Fact]
    public void Assemblies_HaveConsistentDeploymentMetadataAndVersion()
    {
        var coreAssembly = typeof(RpgAppSession).Assembly;
        var guiAssembly = typeof(MainWindow).Assembly;

        Assert.Equal("App", coreAssembly.GetName().Name);
        Assert.Equal("GenshinGui", guiAssembly.GetName().Name);

        var coreProduct = coreAssembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
        var guiProduct = guiAssembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
        var guiVersion = guiAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        Assert.False(string.IsNullOrWhiteSpace(coreProduct));
        Assert.Equal(coreProduct, guiProduct);
        Assert.NotNull(guiVersion);
        Assert.StartsWith("1.0.0", guiVersion);
    }

    [Fact]
    public void CoreAssembly_EmbedsOfflineCatalogSampleData()
    {
        var provider = new StubGenshinCatalogProvider();
        var ids = provider.GetAvailableIds();

        Assert.Equal(5, ids.Count);
        foreach (var id in ids)
        {
            var model = provider.GetCharacter(id);
            Assert.NotNull(model);
            Assert.False(string.IsNullOrWhiteSpace(model!.Name));
        }
    }

    [Fact]
    public void GuiAssembly_EmbedsAppIconAndAllOfflinePortraitResources()
    {
        var guiAssembly = typeof(MainWindow).Assembly;
        using var gResourcesStream = guiAssembly.GetManifestResourceStream("GenshinGui.g.resources");
        Assert.NotNull(gResourcesStream);

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var reader = new ResourceReader(gResourcesStream!);
        foreach (DictionaryEntry entry in reader)
        {
            if (entry.Key is string key)
                keys.Add(key);
        }

        Assert.Contains("assets/app.ico", keys);
        string[] expectedPortraits =
        [
            "assets/portraits/default.png",
            "assets/portraits/diluc.png",
            "assets/portraits/raiden.png",
            "assets/portraits/zhongli.png",
            "assets/portraits/barbara.png",
            "assets/portraits/kaeya.png",
            "assets/portraits/priest_forais.png",
            "assets/portraits/thief_yharnam.png",
            "assets/portraits/archer_lordran.png",
            "assets/portraits/ranger_orin.png",
            "assets/portraits/guardian_grim.png",
            "assets/portraits/cave_troll.png"
        ];

        foreach (var portraitKey in expectedPortraits)
        {
            Assert.Contains(portraitKey, keys);
        }
    }

    [Fact]
    public void StoragePaths_DefaultToLocalAppData_NotProgramInstallFolder()
    {
        var defaultDir = AppStoragePaths.ResolveDefaultBaseDirectory();
        var paths = AppStoragePaths.CreateDefault();

        Assert.Contains(AppStoragePaths.DefaultAppFolderName, defaultDir, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Program Files", defaultDir, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("repository.json", paths.RepositoryFilePath, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(new[] { "--data-dir", @"C:\CustomData", "list" }, @"C:\CustomData", new[] { "list" })]
    [InlineData(new[] { @"--data-dir=D:\Saves\Genshin", "duel", "Diluc", "Kaeya" }, @"D:\Saves\Genshin", new[] { "duel", "Diluc", "Kaeya" })]
    [InlineData(new[] { "help" }, null, new[] { "help" })]
    public void ParseDataDirArgument_ExtractsCustomDirectoryAndPreservesCliCommands(
        string[] rawArgs,
        string? expectedDataDir,
        string[] expectedRemaining)
    {
        var actualDataDir = RpgAppSession.ParseDataDirArgument(rawArgs, out var remaining);

        Assert.Equal(expectedDataDir, actualDataDir);
        Assert.Equal(expectedRemaining, remaining);
    }
}
