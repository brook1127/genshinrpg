using System.Net;
using App.CLI;
using App.CLI.Strategies;
using App.Core.Characters;
using App.Core.Combat;
using App.Core.Text;
using App.Infra.Api;
using App.Infra.Data;
using App.Infra.Display;
using Moq;

namespace Tests.CLI;

public class Practical15PersistenceCliTests : IDisposable
{
    private sealed class CountingPngHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, (byte)RequestCount };
            var resp = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(png)
            };
            resp.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            return Task.FromResult(resp);
        }
    }

    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"prac15_cli_test_{Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    [Fact]
    public void AppStoragePaths_ResolvesOsStandardAndCustomDirectories()
    {
        var defaultPaths = AppStoragePaths.CreateDefault();
        Assert.False(string.IsNullOrWhiteSpace(defaultPaths.BaseDirectory));
        Assert.EndsWith("repository.json", defaultPaths.RepositoryFilePath);

        var custom = AppStoragePaths.FromDirectory(_tempRoot);
        custom.EnsureDirectoriesExist();
        Assert.True(Directory.Exists(custom.BaseDirectory));
        Assert.True(Directory.Exists(custom.CatalogCacheDirectory));
        Assert.True(Directory.Exists(custom.PortraitsCacheDirectory));
    }

    [Fact]
    public void Topic1_CatalogPortraitAndCacheCommands_DownloadOnceAndServeFromBuffer()
    {
        var paths = AppStoragePaths.FromDirectory(_tempRoot);
        var handler = new CountingPngHandler();
        using var http = new HttpClient(handler);

        var portraitCache = new LocalPortraitCacheService(paths.PortraitsCacheDirectory, http);
        var catalog = new CachedCatalogProvider(new StubGenshinCatalogProvider(), paths.CatalogCacheDirectory, portraitCache);

        var displayer = new Mock<IDisplayer>();
        var game = new Game(displayer.Object);
        var doc = new TextDocument("Каталог", displayer.Object);
        var repo = new JsonRepositoryManager(paths.RepositoryFilePath);

        var cli = new App.CLI.CLI(displayer.Object);
        cli.UseStrategy(new InformationCommandStrategy(game, doc, displayer.Object, catalog, portraitCache, paths));
        cli.UseStrategy(new TransformCommandStrategy(game, displayer.Object, catalogProvider: catalog, portraitCache: portraitCache));
        cli.UseStrategy(new InfrastructureCommandStrategy(game, doc, repo, displayer.Object));

        var firstFetch = cli.ExecCommand("catalog-portrait diluc");
        Assert.True(firstFetch.Success);
        Assert.Equal(1, handler.RequestCount);

        var secondFetch = cli.ExecCommand("catalog-portrait diluc");
        Assert.True(secondFetch.Success);
        Assert.Equal(1, handler.RequestCount);

        var showRes = cli.ExecCommand("catalog-show diluc");
        Assert.True(showRes.Success);
        Assert.Equal(1, handler.RequestCount);
        displayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("Локальний портрет (буфер):"))), Times.AtLeastOnce);

        var importRes = cli.ExecCommand("import-char diluc");
        Assert.True(importRes.Success);
        var diluc = game.FindCharacter("Diluc")!;
        Assert.NotNull(diluc.LocalGraphicPath);
        Assert.True(File.Exists(diluc.LocalGraphicPath));
        Assert.Equal(1, handler.RequestCount);

        var infoRes = cli.ExecCommand("cache-info");
        Assert.True(infoRes.Success);
        displayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("diluc") && s.Contains("з буфера=2"))), Times.AtLeastOnce);

        var clearRes = cli.ExecCommand("cache-clear diluc");
        Assert.True(clearRes.Success);
        Assert.False(portraitCache.HasCachedPortrait("diluc"));
    }

    [Fact]
    public void Topic2_CustomCharactersAndBattleState_PersistAcrossRestartsAndContinueFromLastSave()
    {
        var paths = AppStoragePaths.FromDirectory(_tempRoot);
        var displayer1 = new Mock<IDisplayer>();

        var game1 = new Game(displayer1.Object);
        var doc1 = new TextDocument("Хроніка", displayer1.Object);
        var ch1 = new Heading("Розділ 1", 1, doc1.Root);
        ch1.Add(new Paragraph("Початок пригоди."));
        doc1.Root.Add(ch1);
        var repo1 = new JsonRepositoryManager(paths.RepositoryFilePath);

        var cli1 = new App.CLI.CLI(displayer1.Object);
        cli1.UseStrategy(new TransformCommandStrategy(game1, displayer1.Object));
        cli1.UseStrategy(new InfrastructureCommandStrategy(game1, doc1, repo1, displayer1.Object));
        cli1.UseStrategy(new GameCommandStrategy(game1, displayer1.Object, repository: repo1));

        Assert.True(cli1.ExecCommand("create --name \"Відьмак Геральт\" --hp 160 --power 45 --armor 6 --speed 150 --resist 0.15").Success);
        Assert.True(cli1.ExecCommand("create --name \"Гуль\" --hp 90 --power 15 --armor 2 --speed 90 --resist 0.0").Success);
        Assert.True(cli1.ExecCommand("create --name \"Бард Любисток\" --hp 85 --power 12 --armor 2 --speed 120 --resist 0.1").Success);
        Assert.True(cli1.ExecCommand("equip \"Відьмак Геральт\" --item \"Срібний меч\" --hp 20 --power 10").Success);
        Assert.True(cli1.ExecCommand("start-battle \"Відьмак Геральт\" \"Гуль\"").Success);
        Assert.True(cli1.ExecCommand("act \"Відьмак Геральт\" attack \"Гуль\"").Success);

        var ghoulHpAfterHit = game1.FindCharacter("Гуль")!.Health;
        Assert.True(ghoulHpAfterHit < 90 && ghoulHpAfterHit > 0);
        Assert.True(cli1.ExecCommand("save LastSession").Success);

        var displayer2 = new Mock<IDisplayer>();
        var game2 = new Game(displayer2.Object);
        var doc2 = new TextDocument("Порожній", displayer2.Object);
        var repo2 = new JsonRepositoryManager(paths.RepositoryFilePath);

        var loadedConfig = repo2.LoadGameState(string.Empty);
        Assert.NotNull(loadedConfig);
        game2.StartGame(loadedConfig);
        var loadedHeading = repo2.LoadTextHeading();
        Assert.NotNull(loadedHeading);
        doc2.RestoreFrom(loadedHeading);

        Assert.Equal(3, game2.Characters.Count);
        Assert.NotNull(game2.FindCharacter("Бард Любисток"));
        var restoredHero = game2.FindCharacter("Відьмак Геральт")!;
        var restoredGhoul = game2.FindCharacter("Гуль")!;
        Assert.Equal(180, restoredHero.MaxHealth, precision: 2);
        Assert.Equal(55, restoredHero.Power, precision: 2);
        Assert.Contains(restoredHero.Items, i => i.Name == "Срібний меч");
        Assert.Equal(ghoulHpAfterHit, restoredGhoul.Health, precision: 2);
        Assert.True(game2.CanResumeBattle());
        Assert.Equal("Хроніка", doc2.Title);
        Assert.Single(doc2.Root.Children);

        var inputs = new Queue<string>(["1", "1"]);
        var cli2 = new App.CLI.CLI(displayer2.Object);
        cli2.UseStrategy(new GameCommandStrategy(game2, displayer2.Object, reader: () => inputs.Dequeue(), repository: repo2));

        var continueRes = cli2.ExecCommand("continue");
        Assert.True(continueRes.Success);
        Assert.Contains("Перемога", continueRes.Message);
        Assert.True(restoredGhoul.Health <= 0);
        Assert.False(game2.CanResumeBattle());
    }

    [Fact]
    public void Topic2_PlayPauseWithOption9_AndResumeViaPlayPrompt_ContinuesExactRound()
    {
        var paths = AppStoragePaths.FromDirectory(_tempRoot);
        var displayer = new Mock<IDisplayer>();
        var repo = new JsonRepositoryManager(paths.RepositoryFilePath);

        var game1 = new Game(displayer.Object);
        var hero = game1.CreateCharacter("Лицар", 200, 45, 0.1, armor: 5, speed: 140, notifyDisplayer: false);
        var boss = game1.CreateCharacter("Орк", 110, 20, 0.0, armor: 3, speed: 90, notifyDisplayer: false);

        var session1Inputs = new Queue<string>(["1", "1", "1", "9"]);
        var strategy1 = new GameCommandStrategy(game1, displayer.Object, reader: () => session1Inputs.Dequeue(), repository: repo);
        var pauseRes = strategy1.ExecCommand("play", new ArgParser().Parse("play"));

        Assert.True(pauseRes.Success);
        Assert.Contains("призупинено", pauseRes.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, game1.Turns.Count);
        Assert.False(game1.Turns[1].IsCompleted);
        Assert.Equal(68, boss.Health, precision: 2);
        var bossHpAtPause = boss.Health;

        var game2 = new Game(displayer.Object);
        Assert.True(game2.LoadGameState(repo, string.Empty));
        Assert.True(game2.CanResumeBattle());
        Assert.Equal(2, game2.Turns.Count);
        Assert.False(game2.Turns[1].IsCompleted);

        var session2Inputs = new Queue<string>(["y", "1", "1"]);
        var strategy2 = new GameCommandStrategy(game2, displayer.Object, reader: () => session2Inputs.Dequeue(), repository: repo);
        var resumeRes = strategy2.ExecCommand("play", new ArgParser().Parse("play"));

        Assert.True(resumeRes.Success);
        Assert.Contains("Перемога", resumeRes.Message);
        Assert.Equal(3, game2.Turns.Count);
        Assert.All(game2.Turns, t => Assert.True(t.IsCompleted));
        Assert.True(game2.FindCharacter("Орк")!.Health <= 0);
        Assert.True(bossHpAtPause < 110);
    }

    [Fact]
    public void Topic2_OverwriteSameSaveName_TracksLastSaveAndSupportsDeleteSave()
    {
        var paths = AppStoragePaths.FromDirectory(_tempRoot);
        var displayer = new Mock<IDisplayer>();
        var game = new Game(displayer.Object);
        var doc = new TextDocument("Док", displayer.Object);
        var repo = new JsonRepositoryManager(paths.RepositoryFilePath);
        var infra = new InfrastructureCommandStrategy(game, doc, repo, displayer.Object);
        var parser = new ArgParser();

        var hero = game.CreateCharacter("Стрілець", 100, 25, 0.1, notifyDisplayer: false);
        infra.ExecCommand("save", parser.Parse("save SlotA"));

        hero.TakeDamage(40);
        infra.ExecCommand("save", parser.Parse("save SlotB"));

        hero.Heal(20);
        infra.ExecCommand("save", parser.Parse("save SlotA"));

        Assert.Equal("SlotA", repo.GetLastSaveName());

        var loaded = repo.LoadGameState("SlotA")!;
        Assert.Equal(80, loaded.Characters.Single().Health, precision: 2);

        var loadedLast = repo.LoadGameState(string.Empty)!;
        Assert.Equal(80, loadedLast.Characters.Single().Health, precision: 2);

        var savesRes = infra.ExecCommand("saves", parser.Parse("saves"));
        Assert.True(savesRes.Success);
        displayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("SlotA [ОСТАННІЙ СЕЙВ]"))), Times.Once);

        Assert.True(infra.ExecCommand("delete-save", parser.Parse("delete-save SlotA")).Success);
        Assert.Equal("SlotB", repo.GetLastSaveName());
    }
}
