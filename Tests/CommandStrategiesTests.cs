using App.CLI;
using App.CLI.Strategies;
using App.Core.Characters;
using App.Core.Strategy;
using App.Core.Text;
using App.Infra.Data;
using Moq;

namespace Tests.CLI;

public class CommandStrategiesTests
{
    private readonly Mock<App.Infra.Display.IDisplayer> _mockDisplayer = new();
    private readonly ArgParser _parser = new();

    [Fact]
    public void InfoStrategy_List_DisplaysCharacterTable()
    {
        var game = new Game(_mockDisplayer.Object);
        var doc = new TextDocument("Тест", _mockDisplayer.Object);
        game.CreateCharacter("Орін", 120, 25, 0.1);

        var strategy = new InformationCommandStrategy(game, doc, _mockDisplayer.Object);
        var args = _parser.Parse("list");

        var result = strategy.ExecCommand("list", args);

        Assert.True(result.Success);
        _mockDisplayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("Орін") && s.Contains("Ім'я"))), Times.Once);
    }

    [Fact]
    public void InfoStrategy_Show_DisplaysCharacterWithGraphicUrl()
    {
        var game = new Game(_mockDisplayer.Object);
        var doc = new TextDocument("Тест", _mockDisplayer.Object);
        game.CreateCharacter("Вартовий Грім", 140, 22, 0.2, graphicUrl: "https://game.optima/grim.png");

        var strategy = new InformationCommandStrategy(game, doc, _mockDisplayer.Object);
        var args = _parser.Parse("show \"Вартовий Грім\"");

        var result = strategy.ExecCommand("show", args);

        Assert.True(result.Success);
        _mockDisplayer.Verify(d => d.Display(It.Is<string>(s =>
            s.Contains("Вартовий Грім") &&
            s.Contains("https://game.optima/grim.png"))), Times.Once);
    }

    [Fact]
    public void InfoStrategy_Show_NonExistent_ReturnsFail()
    {
        var game = new Game(_mockDisplayer.Object);
        var doc = new TextDocument("Тест", _mockDisplayer.Object);
        var strategy = new InformationCommandStrategy(game, doc, _mockDisplayer.Object);
        var args = _parser.Parse("show Невідомий");

        var result = strategy.ExecCommand("show", args);

        Assert.False(result.Success);
    }

    [Fact]
    public void TransformStrategy_CreateWithArgs_AddsCharacterWithAllParameters()
    {
        var game = new Game(_mockDisplayer.Object);
        var strategy = new TransformCommandStrategy(game, _mockDisplayer.Object);
        var args = _parser.Parse("create --name \"Ельф Леголас\" --hp 115 --power 28 --resist 0.14 --graphic \"assets/legolas.png\" --ability \"Влучний постріл\" --item \"Лук вітру\"");

        var result = strategy.ExecCommand("create", args);

        Assert.True(result.Success);
        var created = Assert.IsType<Character>(result.Data);
        Assert.Equal("Ельф Леголас", created.Name);
        Assert.Equal(130, created.Health);
        Assert.Equal(31, created.Power);
        Assert.Equal(0.14, created.Resistance);
        Assert.Equal("assets/legolas.png", created.GraphicUrl);
        Assert.Contains(created.Abilities, a => a.Name == "Влучний постріл");
        Assert.Contains(created.Items, i => i.Name == "Лук вітру");
    }

    [Fact]
    public void TransformStrategy_SetStrategy_UpdatesAttackStrategy()
    {
        var game = new Game(_mockDisplayer.Object);
        var hero = game.CreateCharacter("Воїн", 100, 20, 0.1);
        var strategy = new TransformCommandStrategy(game, _mockDisplayer.Object);
        var args = _parser.Parse("set-strategy Воїн critical");

        var result = strategy.ExecCommand("set-strategy", args);

        Assert.True(result.Success);
        Assert.IsType<CriticalAttackStrategy>(hero.AttackStrategy);
    }

    [Fact]
    public void TransformStrategy_EquipAndLearn_EnhanceCharacter()
    {
        var game = new Game(_mockDisplayer.Object);
        var hero = game.CreateCharacter("Герой", 100, 20, 0.1);
        var strategy = new TransformCommandStrategy(game, _mockDisplayer.Object);

        strategy.ExecCommand("equip", _parser.Parse("equip Герой --item \"Щит честі\" --hp 20 --power 5"));
        strategy.ExecCommand("learn", _parser.Parse("learn Герой --skill \"Розсікаючий удар\" --power 35"));

        Assert.Contains(hero.Items, i => i.Name == "Щит честі");
        Assert.Equal(120, hero.Health);
        Assert.Equal(25, hero.Power);
        Assert.Contains(hero.Abilities, a => a.Name == "Розсікаючий удар");
    }

    [Fact]
    public void InfraStrategy_SaveAndLoad_MaintainsPersistence()
    {
        var testFile = Path.Combine(Path.GetTempPath(), $"test_repo_{Guid.NewGuid()}.json");
        try
        {
            var repoManager = new JsonRepositoryManager(testFile);
            var game = new Game(_mockDisplayer.Object);
            var doc = new TextDocument("Журнал", _mockDisplayer.Object);
            game.CreateCharacter("Маг", 80, 40, 0.05, graphicUrl: "https://art/mage.png");

            var strategy = new InfrastructureCommandStrategy(game, doc, repoManager, _mockDisplayer.Object);

            var saveRes = strategy.ExecCommand("save", _parser.Parse("save TestSave1"));
            Assert.True(saveRes.Success);

            game.Characters.Clear();
            Assert.Empty(game.Characters);

            var loadRes = strategy.ExecCommand("load", _parser.Parse("load TestSave1"));
            Assert.True(loadRes.Success);
            Assert.Single(game.Characters);
            Assert.Equal("Маг", game.Characters[0].Name);
            Assert.Equal("https://art/mage.png", game.Characters[0].GraphicUrl);
        }
        finally
        {
            if (File.Exists(testFile)) File.Delete(testFile);
        }
    }
}
