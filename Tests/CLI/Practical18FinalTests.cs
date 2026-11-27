using System.Globalization;
using App.CLI;
using App.CLI.Dialog;
using App.CLI.Strategies;
using App.Core.Catalog;
using App.Core.Characters;
using App.Core.Text;
using App.Infra.Api;
using App.Infra.Display;
using Genshin.Gui.Services;
using Genshin.Gui.ViewModels;
using Moq;

namespace Tests.CLI;

public class Practical18FinalTests : IDisposable
{
    private sealed class CountingCatalogProvider : ICharacterCatalogProvider
    {
        private readonly StubGenshinCatalogProvider _inner = new();
        public int IdsCalls { get; private set; }
        public int CharacterCalls { get; private set; }

        public IReadOnlyList<string> GetAvailableIds()
        {
            IdsCalls++;
            return _inner.GetAvailableIds();
        }

        public string? GetRawCharacterJson(string id)
        {
            CharacterCalls++;
            return _inner.GetRawCharacterJson(id);
        }

        public CatalogCharacterModel? GetCharacter(string id) => _inner.GetCharacter(id);
        public IReadOnlyList<CatalogCharacterModel> GetAllCharacters() => _inner.GetAllCharacters();
    }

    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"prac18_final_{Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    [Fact]
    public void ArgsGetOption_ParsesDotAndCommaDecimalsUnderUkrainianCulture()
    {
        var prevCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("uk-UA");
            var parser = new ArgParser();

            var dotArgs = parser.Parse("create --name Тест --hp 125.5 --resist 0.25");
            var commaArgs = parser.Parse("create --name Тест --hp 125,5 --resist 0,25");

            Assert.Equal(125.5, dotArgs.GetOption<double>("hp"), precision: 3);
            Assert.Equal(0.25, dotArgs.GetOption<double>("resist"), precision: 3);
            Assert.Equal(125.5, commaArgs.GetOption<double>("hp"), precision: 3);
            Assert.Equal(0.25, commaArgs.GetOption<double>("resist"), precision: 3);
        }
        finally
        {
            CultureInfo.CurrentCulture = prevCulture;
        }
    }

    [Fact]
    public void CharacterDialog_CreatesCharacterWithArmorSpeedResistAndAssets()
    {
        var game = new Game();
        var inputs = new Queue<string>([
            "Мандрівник",
            "160",
            "34",
            "7",
            "145",
            "0.22",
            "https://example.local/traveler.png",
            "Зоряний меч",
            "Амулет вітру"
        ]);
        var dialog = new CharacterDialog(() => inputs.Dequeue(), _ => { });

        var created = dialog.Run(game);

        Assert.NotNull(created);
        Assert.Equal("Мандрівник", created!.Name);
        Assert.Equal(170, created.MaxHealth, precision: 2);
        Assert.Equal(36, created.Power, precision: 2);
        Assert.Equal(7, created.BaseArmor, precision: 2);
        Assert.Equal(145, created.BaseSpeed, precision: 2);
        Assert.Equal(0.22, created.Resistance, precision: 2);
        Assert.Equal("https://example.local/traveler.png", created.GraphicUrl);
        Assert.Contains(created.Abilities, a => a.Name == "Зоряний меч");
        Assert.Contains(created.Items, i => i.Name == "Амулет вітру");
    }

    [Fact]
    public void CatalogRefreshCommands_InvalidateDiskCacheAndReloadFromProvider()
    {
        var inner = new CountingCatalogProvider();
        var cacheDir = Path.Combine(_tempRoot, "catalog");
        var cached = new CachedCatalogProvider(inner, cacheDir);
        var displayer = new Mock<IDisplayer>();
        var game = new Game(displayer.Object);
        var doc = new TextDocument("Журнал", displayer.Object);

        var cli = new App.CLI.CLI(displayer.Object);
        cli.UseStrategy(new InformationCommandStrategy(game, doc, displayer.Object, cached));

        Assert.True(cli.ExecCommand("catalog").Success);
        Assert.Equal(1, inner.IdsCalls);

        Assert.True(cli.ExecCommand("catalog").Success);
        Assert.Equal(1, inner.IdsCalls);

        Assert.True(cli.ExecCommand("catalog --refresh").Success);
        Assert.Equal(2, inner.IdsCalls);

        Assert.True(cli.ExecCommand("catalog-refresh").Success);
        Assert.Equal(3, inner.IdsCalls);
    }

    [Fact]
    public async Task MainViewModel_LoadCatalogWithForceRefresh_ClearsCachedJsonAndRefetches()
    {
        var inner = new CountingCatalogProvider();
        var cacheDir = Path.Combine(_tempRoot, "cache", "catalog");
        var cached = new CachedCatalogProvider(inner, cacheDir);

        using var vm = new MainViewModel(
            customDataDir: _tempRoot,
            dispatcher: new ImmediateUiDispatcher(),
            imageLoader: new WpfPortraitImageLoader(),
            catalogProviderOverride: cached);

        await vm.LoadCatalogAsync(forceRefresh: false);
        Assert.Equal(1, inner.IdsCalls);

        await vm.LoadCatalogAsync(forceRefresh: false);
        Assert.Equal(1, inner.IdsCalls);

        await vm.LoadCatalogAsync(forceRefresh: true);
        Assert.Equal(2, inner.IdsCalls);
        Assert.Equal(5, vm.FilteredCatalogCards.Count);
    }
}
