using System.Net;
using System.Windows;
using App.Core.Catalog;
using App.Core.Characters;
using App.Infra.Api;
using Genshin.Gui;
using Genshin.Gui.Services;
using Genshin.Gui.ViewModels;

namespace Tests.Gui;

public class Practical16GuiTests : IDisposable
{
    private sealed class StubPngHttpHandler : HttpMessageHandler
    {
        private static readonly byte[] ValidPng1x1 = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(ValidPng1x1)
            };
            resp.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            return Task.FromResult(resp);
        }
    }

    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"prac16_gui_test_{Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    [Fact]
    public void GuiDisplayer_AppendsLinesInlineAndClears()
    {
        var displayer = new GuiDisplayer(new ImmediateUiDispatcher());
        string? latest = null;
        displayer.OutputUpdated += text => latest = text;

        displayer.Display("Рядок 1");
        displayer.DisplayInline("> ");
        displayer.Display(new CharacterDto(new Character("Тест", 100, 20)));

        Assert.NotNull(latest);
        Assert.Contains("Рядок 1", latest);
        Assert.Contains("> ", latest);
        Assert.Contains("Тест", latest);

        displayer.Clear();
        Assert.Equal(string.Empty, displayer.CurrentText);
        Assert.Equal(string.Empty, latest);
    }

    [Fact]
    public async Task GuiInputChannel_UnblocksReadLineAndTracksWaitingState()
    {
        using var channel = new GuiInputChannel();
        var states = new List<bool>();
        channel.WaitingStateChanged += s => states.Add(s);

        var readTask = Task.Run(() => channel.ReadLine());
        await Task.Delay(50);
        Assert.True(channel.IsWaitingForInput);

        channel.SubmitInput("1");
        var value = await readTask;

        Assert.Equal("1", value);
        Assert.False(channel.IsWaitingForInput);
        Assert.Contains(true, states);
        Assert.Contains(false, states);
    }

    [Fact]
    public void WpfPortraitImageLoader_LoadsCachedPngWithoutLockingFileAndFallsBackOffline()
    {
        var cacheDir = Path.Combine(_tempRoot, "portraits");
        var validPng = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        var handler = new StubPngHttpHandler();
        using var http = new HttpClient(handler);
        var cache = new LocalPortraitCacheService(cacheDir, http);
        var loader = new WpfPortraitImageLoader();

        var fallback = loader.ResolvePortrait("diluc", null, cache);
        Assert.Equal(PortraitSourceKind.EmbeddedFallback, fallback.SourceKind);
        Assert.Contains("diluc.png", fallback.ResolvedSource, StringComparison.OrdinalIgnoreCase);

        var customFallback = loader.ResolvePortrait("Новий Лучник Тест", null, cache);
        Assert.Equal(PortraitSourceKind.EmbeddedFallback, customFallback.SourceKind);
        Assert.Contains("default.png", customFallback.ResolvedSource, StringComparison.OrdinalIgnoreCase);

        var fetch = cache.GetOrDownloadPortrait("diluc", "https://genshin.jmp.blue/characters/diluc/portrait");
        Assert.True(fetch.Success);

        var cached = loader.ResolvePortrait("diluc", fetch.LocalFilePath, cache);
        Assert.Equal(PortraitSourceKind.LocalCache, cached.SourceKind);
        Assert.Equal("Локальний кеш", cached.BadgeText);
        Assert.NotNull(cached.Image);
        Assert.Equal(validPng.Length, new FileInfo(cached.ResolvedSource).Length);

        int removed = cache.ClearCache("diluc");
        Assert.Equal(1, removed);
    }

    [Fact]
    public async Task MainViewModel_CatalogCards_LoadFilterCacheAndImportIntoGame()
    {
        var handler = new StubPngHttpHandler();
        using var http = new HttpClient(handler);
        var portraitsDir = Path.Combine(_tempRoot, "cache", "portraits");
        var portraitCache = new LocalPortraitCacheService(portraitsDir, http);
        var catalogProvider = new StubGenshinCatalogProvider();

        using var vm = new MainViewModel(
            customDataDir: _tempRoot,
            dispatcher: new ImmediateUiDispatcher(),
            imageLoader: new WpfPortraitImageLoader(),
            catalogProviderOverride: catalogProvider,
            portraitCacheOverride: portraitCache);

        await vm.LoadCatalogAsync();

        Assert.Equal(5, vm.FilteredCatalogCards.Count);
        Assert.Contains(vm.FilteredCatalogCards, c => c.Id == "diluc" && c.Name == "Diluc" && c.Element == "Pyro");

        vm.SelectedElementFilter = "Pyro";
        Assert.Single(vm.FilteredCatalogCards);
        Assert.Equal("Diluc", vm.FilteredCatalogCards[0].Name);

        vm.SelectedElementFilter = "Усі";
        vm.CatalogSearchQuery = "Shogun";
        Assert.Single(vm.FilteredCatalogCards);
        Assert.Equal("Raiden Shogun", vm.FilteredCatalogCards[0].Name);

        vm.CatalogSearchQuery = string.Empty;
        vm.SelectedCatalogCard = vm.FilteredCatalogCards.First(c => c.Id == "diluc");

        await vm.CacheSelectedPortraitAsync();
        Assert.True(vm.SelectedCatalogCard.IsPortraitCached);
        Assert.Equal("Локальний кеш", vm.SelectedCatalogCard.PortraitBadgeText);
        Assert.Equal(1, handler.RequestCount);

        vm.ImportCatalogCharacterCommand.Execute(vm.SelectedCatalogCard);
        Assert.True(vm.SelectedCatalogCard.IsImportedToGame);
        Assert.Contains(vm.RosterCharacters, r => r.Name == "Diluc");
        Assert.NotNull(vm.Session.Game.FindCharacter("Diluc"));
    }

    [Fact]
    public async Task MainViewModel_TextGameLoop_And_SaveSelectionButtons_WorkEndToEnd()
    {
        using var vm = new MainViewModel(
            customDataDir: _tempRoot,
            dispatcher: new ImmediateUiDispatcher(),
            catalogProviderOverride: new StubGenshinCatalogProvider());

        vm.Session.Game.Characters.Clear();
        var hero = vm.Session.Game.CreateCharacter("Лицар", 200, 45, 0.1, armor: 5, speed: 140, notifyDisplayer: false);
        var boss = vm.Session.Game.CreateCharacter("Орк", 110, 20, 0.0, armor: 3, speed: 90, notifyDisplayer: false);
        vm.Session.AttachCharacterObserver(hero);
        vm.Session.AttachCharacterObserver(boss);
        vm.RefreshAllUiState();

        vm.SaveNameInput = "BeforeBattle";
        vm.SaveGameCommand.Execute(null);
        Assert.Contains(vm.SaveSlots, s => s.SaveName == "BeforeBattle");

        var playTask = vm.ExecuteCliCommandAsync("play");
        await WaitUntilAsync(() => vm.IsWaitingForUserInput);

        vm.SendLoopChoice("1");
        await WaitUntilAsync(() => vm.IsWaitingForUserInput && vm.ConsoleOutput.Contains("суперника"));
        vm.SendLoopChoice("1");

        await WaitUntilAsync(() => vm.IsWaitingForUserInput && vm.ConsoleOutput.Contains("1 - атака"));
        vm.SendLoopChoice("1");
        await WaitUntilAsync(() => vm.IsWaitingForUserInput && vm.ConsoleOutput.Contains("Раунд 2"));
        vm.SendLoopChoice("9");

        await playTask;

        Assert.False(vm.IsInteractiveLoopActive);
        Assert.Contains("призупинено та збережено у 'LastSave'", vm.ConsoleOutput);
        Assert.Contains(vm.SaveSlots, s => s.SaveName == "LastSave" && s.IsBattleActive);

        var beforeSlot = vm.SaveSlots.First(s => s.SaveName == "BeforeBattle");
        vm.LoadSaveBySlotCommand.Execute(beforeSlot);
        Assert.Equal(110, vm.Session.Game.FindCharacter("Орк")!.Health, precision: 2);
        Assert.False(vm.HasActiveBattlePreview);

        vm.SelectedSaveSlot = vm.SaveSlots.First(s => s.SaveName == "LastSave");
        vm.LoadSelectedSaveCommand.Execute(null);
        Assert.True(vm.Session.Game.FindCharacter("Орк")!.Health < 110);
        Assert.True(vm.HasActiveBattlePreview);

        var continueTask = vm.ExecuteCliCommandAsync($"continue \"{vm.SelectedSaveSlot.SaveName}\"");
        await WaitUntilAsync(() => vm.IsWaitingForUserInput && vm.ConsoleOutput.Contains("Продовження бою"));
        vm.SendLoopChoice("1");
        await WaitUntilAsync(() => vm.IsWaitingForUserInput || continueTask.IsCompleted);
        if (!continueTask.IsCompleted)
        {
            vm.SendLoopChoice("1");
        }
        await continueTask;

        Assert.Contains("Перемога", vm.ConsoleOutput);
        Assert.False(vm.HasActiveBattlePreview);
        Assert.True(vm.Session.Game.FindCharacter("Орк")!.Health <= 0);
    }

    [Fact]
    public void MainWindow_CanBeConstructedOnStaThreadWithAppResources()
    {
        Exception? threadEx = null;
        var thread = new Thread(() =>
        {
            try
            {
                if (Application.Current == null)
                {
                    var app = new Genshin.Gui.App();
                    app.InitializeComponent();
                }

                using var vm = new MainViewModel(
                    customDataDir: _tempRoot,
                    dispatcher: new ImmediateUiDispatcher(),
                    catalogProviderOverride: new StubGenshinCatalogProvider());

                var window = new MainWindow(vm);
                Assert.NotNull(window.FindName("ConsoleOutputBox"));
                Assert.NotNull(window.FindName("CommandInputBox"));
                window.Close();
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(threadEx);
    }

    private static async Task WaitUntilAsync(Func<bool> predicate, int timeoutMs = 4000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!predicate())
        {
            if (sw.ElapsedMilliseconds > timeoutMs)
                throw new TimeoutException("Timed out waiting for GUI view-model condition.");
            await Task.Delay(20);
        }
    }
}
