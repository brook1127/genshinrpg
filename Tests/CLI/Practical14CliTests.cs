using App.CLI;
using App.CLI.Strategies;
using App.Core.Characters;
using App.Core.Strategy;
using App.Core.Text;
using App.Infra.Api;
using App.Infra.Data;
using Moq;

namespace Tests.CLI;

public class Practical14CliTests : IDisposable
{
    private readonly Mock<App.Infra.Display.IDisplayer> _mockDisplayer = new();
    private readonly string _tempRepoPath = Path.Combine(Path.GetTempPath(), $"prac14_cli_{Guid.NewGuid()}.json");

    public void Dispose()
    {
        if (File.Exists(_tempRepoPath))
            File.Delete(_tempRepoPath);
    }

    private (App.CLI.CLI cli, Game game) CreateCli()
    {
        var game = new Game(_mockDisplayer.Object);
        var doc = new TextDocument("Тест", _mockDisplayer.Object);
        var repo = new JsonRepositoryManager(_tempRepoPath);
        var catalog = new StubGenshinCatalogProvider();

        var cli = new App.CLI.CLI(_mockDisplayer.Object);
        cli.UseStrategy(new InformationCommandStrategy(game, doc, _mockDisplayer.Object, catalog));
        cli.UseStrategy(new TransformCommandStrategy(game, _mockDisplayer.Object, catalogProvider: catalog));
        cli.UseStrategy(new InfrastructureCommandStrategy(game, doc, repo, _mockDisplayer.Object));
        cli.UseStrategy(new GameCommandStrategy(game, _mockDisplayer.Object, repository: repo));

        return (cli, game);
    }

    [Fact]
    public void CatalogAndImportCommands_ParseJsonAndAddCharacterToGame()
    {
        var (cli, game) = CreateCli();

        var listRes = cli.ExecCommand("catalog");
        Assert.True(listRes.Success);

        var showRes = cli.ExecCommand("catalog-show diluc");
        Assert.True(showRes.Success);

        var importRes = cli.ExecCommand("import-char raiden");
        Assert.True(importRes.Success);
        Assert.NotNull(game.FindCharacter("Raiden Shogun"));
    }

    [Fact]
    public void TurnBasedCliCommands_StartActNextTurnHistoryAndSaveLoad_WorkEndToEnd()
    {
        var (cli, game) = CreateCli();
        cli.ExecCommand("import-char diluc");
        cli.ExecCommand("import-char zhongli");

        var startRes = cli.ExecCommand("start-battle Diluc Zhongli");
        Assert.True(startRes.Success);

        var actRes = cli.ExecCommand("act Diluc magic Zhongli");
        Assert.True(actRes.Success);

        var nextRes = cli.ExecCommand("next-turn");
        Assert.True(nextRes.Success);

        var historyRes = cli.ExecCommand("history");
        Assert.True(historyRes.Success);
        Assert.Single(game.GetBattleHistory());

        var statusRes = cli.ExecCommand("status Diluc");
        Assert.True(statusRes.Success);

        var stratRes = cli.ExecCommand("set-strategy Diluc magic");
        Assert.True(stratRes.Success);
        Assert.IsType<MagicAttackStrategy>(game.FindCharacter("Diluc")!.AttackStrategy);

        var saveRes = cli.ExecCommand("save BattleCheckpoint");
        Assert.True(saveRes.Success);

        game.Characters.Clear();
        game.ClearTurns();

        var loadRes = cli.ExecCommand("load BattleCheckpoint");
        Assert.True(loadRes.Success);
        Assert.Equal(2, game.Characters.Count);
        Assert.Equal(2, game.Turns.Count);
        Assert.Single(game.GetBattleHistory());
    }

    [Fact]
    public void InteractivePlay_SupportsMagicAttackAndHistoryAndWins()
    {
        var game = new Game(_mockDisplayer.Object);
        var mage = game.CreateCharacter("Маг", 150, 80, 0.1, armor: 5, speed: 150);
        var golem = game.CreateCharacter("Голем", 60, 10, 0.0, armor: 100, speed: 100);

        var inputs = new Queue<string>(["1", "1", "7", "6"]);
        string ReadInput() => inputs.Count > 0 ? inputs.Dequeue() : "5";

        var strategy = new GameCommandStrategy(game, _mockDisplayer.Object, reader: ReadInput);
        var result = strategy.ExecCommand("play", new ArgParser().Parse("play"));

        Assert.True(result.Success);
        Assert.True(golem.Health <= 0);
        Assert.Contains("Перемога", result.Message);
        Assert.Single(game.GetBattleHistory());
    }
}
