using App.CLI.Commands;
using App.CLI.Presenter;
using App.Core.Characters;
using App.Core.Text;
using App.Infra.Data;
using Tests.Mocks;
using Xunit;

namespace Tests.Patterns;

public class CommandPatternTests
{
    private readonly DisplayerMock _displayerMock = new();
    private readonly ConsolePresenter _presenter;
    private readonly Game _game;
    private readonly TextDocument _doc;
    private readonly JsonRepositoryManager _repoManager;
    private readonly CommandHandler _commandHandler;

    public CommandPatternTests()
    {
        _presenter = new ConsolePresenter(_displayerMock);
        _game = new Game(_displayerMock);
        _doc = new TextDocument("Тестовий документ", _displayerMock);
        _repoManager = new JsonRepositoryManager("dummy.json");
        _commandHandler = new CommandHandler(_game, _doc, _repoManager, _presenter);
    }

    [Fact]
    public void Commands_ShouldBeRegisteredInCommandHandler()
    {

        Assert.NotNull(_commandHandler.Commands);
        Assert.True(_commandHandler.Commands.ContainsKey("help"));
        Assert.True(_commandHandler.Commands.ContainsKey("create-char"));
        Assert.True(_commandHandler.Commands.ContainsKey("list-chars"));
        Assert.True(_commandHandler.Commands.ContainsKey("show-doc"));
        Assert.True(_commandHandler.Commands.ContainsKey("add-para"));
        Assert.True(_commandHandler.Commands.ContainsKey("save"));
        Assert.True(_commandHandler.Commands.ContainsKey("load-info"));
        Assert.True(_commandHandler.Commands.ContainsKey("attack"));
        Assert.True(_commandHandler.Commands.ContainsKey("doc-stats"));
    }

    [Fact]
    public void RegisterCommand_CustomCommand_ShouldExtendHandlerWithoutModifyingItsCode()
    {

        var executed = false;
        var customCommand = new CustomTestCommand(() => executed = true);

        _commandHandler.RegisterCommand(customCommand);
        _commandHandler.Execute("custom-test arg1 arg2");

        Assert.True(executed);
    }

    [Fact]
    public void AttackCharCommand_WhenBothCharactersExist_ShouldPerformAttack()
    {

        var attacker = _game.CreateCharacter("Воїн", 100, 30, 0.1);
        var defender = _game.CreateCharacter("Орк", 100, 20, 0.2);
        _displayerMock.Reset();

        _commandHandler.Execute("attack Воїн Орк");

        Assert.Equal(76, defender.Health);
        Assert.Contains(_displayerMock.Lines, l => l.Contains("[Успіх] Атаку успішно здійснено"));
    }

    [Fact]
    public void AttackCharCommand_WhenTargetNotFound_ShouldShowWarning()
    {

        _game.CreateCharacter("Воїн", 100, 30, 0.1);
        _displayerMock.Reset();

        _commandHandler.Execute("attack Воїн Невідомий");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("[Увага] Цільового персонажа 'Невідомий' не знайдено."));
    }

    [Fact]
    public void DocStatsCommand_ShouldInvokeVisitorAndShowStats()
    {

        _doc.Root.Add(new Paragraph("Перше речення тексту"));
        _doc.Root.Add(new Paragraph("Друге речення"));
        _displayerMock.Reset();

        _commandHandler.Execute("doc-stats");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("СТАТИСТИКА СТРУКТУРИ ДОКУМЕНТА (VISITOR)"));
        Assert.Contains(_displayerMock.Lines, l => l.Contains("Параграфів (Paragraph): 2"));
    }

    private class CustomTestCommand(Action action) : ICommand
    {
        private readonly Action _action = action;
        public string Name => "custom-test";
        public string Description => "тестова кастомна команда";

        public void Execute(string[] args) => _action();
    }
}
