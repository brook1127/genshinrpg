using App.CLI;
using App.CLI.Strategies;
using App.Core.Characters;
using Moq;

namespace Tests.CLI;

public class GameLoopTests
{
    private readonly Mock<App.Infra.Display.IDisplayer> _mockDisplayer = new();
    private readonly ArgParser _parser = new();

    [Fact]
    public void SingleAttack_BetweenTwoCharacters_ExecutesSuccessfully()
    {
        var game = new Game(_mockDisplayer.Object);
        var hero = game.CreateCharacter("Герой", 100, 30, 0.0);
        var monster = game.CreateCharacter("Монстр", 100, 20, 0.1);

        var strategy = new GameCommandStrategy(game, _mockDisplayer.Object);
        var args = _parser.Parse("attack Герой Монстр");

        var result = strategy.ExecCommand("attack", args);

        Assert.True(result.Success);

        Assert.Equal(73, monster.Health);
    }

    [Fact]
    public void Duel_RunsUntilOneFighterDefeated()
    {
        var game = new Game(_mockDisplayer.Object);
        var fighter1 = game.CreateCharacter("Сильний Боєць", 100, 50, 0.0);
        var fighter2 = game.CreateCharacter("Слабкий Боєць", 30, 10, 0.0);

        var strategy = new GameCommandStrategy(game, _mockDisplayer.Object);
        var args = _parser.Parse("duel \"Сильний Боєць\" \"Слабкий Боєць\"");

        var result = strategy.ExecCommand("duel", args);

        Assert.True(result.Success);
        Assert.True(fighter2.Health <= 0);
        Assert.True(fighter1.Health > 0);
    }

    [Fact]
    public void InteractivePlay_SimulatedFighterTurns_FinishesGame()
    {
        var game = new Game(_mockDisplayer.Object);
        var player = game.CreateCharacter("Гравець", 150, 60, 0.2);
        var enemy = game.CreateCharacter("Ворог", 50, 15, 0.0);

        var inputs = new Queue<string>(new[] { "1", "1", "1" });
        string InputReader() => inputs.Count > 0 ? inputs.Dequeue() : "5";

        var strategy = new GameCommandStrategy(game, _mockDisplayer.Object, reader: InputReader);
        var args = _parser.Parse("play");

        var result = strategy.ExecCommand("play", args);

        Assert.True(result.Success);

        Assert.True(enemy.Health <= 0);
        Assert.Contains("Перемога", result.Message);
    }
}
