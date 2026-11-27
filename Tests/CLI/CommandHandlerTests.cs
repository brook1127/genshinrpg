using App.CLI.Commands;
using App.CLI.Presenter;
using App.Core.Characters;
using App.Core.Text;
using App.Infra.Data;
using Tests.Mocks;
using Xunit;

namespace Tests.CLI.Commands;

public class CommandHandlerTests : IDisposable
{
    private readonly string _tempRepoPath;
    private readonly DisplayerMock _displayerMock;
    private readonly ConsolePresenter _presenter;
    private readonly Game _game;
    private readonly TextDocument _doc;
    private readonly JsonRepositoryManager _repoManager;
    private readonly CommandHandler _handler;

    public CommandHandlerTests()
    {
        _tempRepoPath = Path.Combine(Path.GetTempPath(), $"repo_cli_test_{Guid.NewGuid()}.json");
        _displayerMock = new DisplayerMock();
        _presenter = new ConsolePresenter(_displayerMock);
        _game = new Game(_displayerMock);
        _doc = new TextDocument("Тестовий документ", _displayerMock);
        _repoManager = new JsonRepositoryManager(_tempRepoPath);
        _handler = new CommandHandler(_game, _doc, _repoManager, _presenter);
    }

    public void Dispose()
    {
        if (File.Exists(_tempRepoPath))
        {
            File.Delete(_tempRepoPath);
        }
    }

    [Fact]
    public void Execute_HelpCommand_ShouldShowCommandList()
    {

        _handler.Execute("help");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("Довідник команд системи", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(_displayerMock.Lines, l => l.Contains("create-char"));
        Assert.Contains(_displayerMock.Lines, l => l.Contains("list-chars"));
    }

    [Fact]
    public void Execute_UnknownCommand_ShouldShowWarning()
    {

        _handler.Execute("foo-bar-unknown");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("[Увага] Команду 'foo-bar-unknown' не розпізнано"));
    }

    [Fact]
    public void Execute_EmptyCommand_ShouldDoNothing()
    {

        _handler.Execute("   ");

        Assert.Empty(_displayerMock.Lines);
        Assert.Empty(_displayerMock.Displayables);
    }

    [Fact]
    public void Execute_ShowDocCommand_ShouldPrintDocumentStructure()
    {

        _displayerMock.Reset();

        _handler.Execute("show-doc");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("--- Структура та зміст документа ---"));
        Assert.Single(_displayerMock.Displayables);
    }

    [Fact]
    public void Execute_AddParaCommand_WithArguments_ShouldAddParagraphToDocument()
    {

        _displayerMock.Reset();

        _handler.Execute("add-para Важливе повідомлення для дослідження");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("[Успіх] Абзац успішно додано до документа."));
        Assert.Single(_doc.Root.Children);
        var paragraph = Assert.IsType<Paragraph>(_doc.Root.Children[0]);
        Assert.Equal("Важливе повідомлення для дослідження", paragraph.Content);
    }

    [Fact]
    public void Execute_ListChars_WhenEmpty_ShouldShowWarning()
    {

        _displayerMock.Reset();

        _handler.Execute("list-chars");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("[Увага] У реєстрі ще немає персонажів."));
    }

    [Fact]
    public void Execute_ListChars_WhenHasCharacters_ShouldRenderCards()
    {

        _game.CreateCharacter("Ельф", 90, 30, 0.05);
        _displayerMock.Reset();

        _handler.Execute("list-chars");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("РЕЄСТР АКТИВНИХ ПЕРСОНАЖІВ"));
        Assert.Contains(_displayerMock.Lines, l => l.Contains("[КАРТКА ПЕРСОНАЖА: Ельф]"));
    }

    [Fact]
    public void Execute_SaveCommand_ShouldWriteToRepositoryFile()
    {

        _game.CreateCharacter("Вартовий", 120, 20, 0.1);
        _displayerMock.Reset();

        _handler.Execute("save AutoSaveTest");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("Дані зафіксовано у сховищі під міткою: 'AutoSaveTest'"));
        Assert.True(File.Exists(_tempRepoPath));

        var repo = _repoManager.LoadRepository();
        Assert.True(repo.Saves!.ContainsKey("Characters"));
        Assert.True(repo.Saves.ContainsKey("Documents"));
    }

    [Fact]
    public void Execute_LoadInfoCommand_ShouldDisplayRepoMetadata()
    {

        _handler.Execute("save FirstSave");
        _displayerMock.Reset();

        _handler.Execute("load-info");

        Assert.Contains(_displayerMock.Lines, l => l.Contains("Метадані локального репозиторію", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(_displayerMock.Lines, l => l.Contains("FirstSave"));
    }

    [Fact]
    public void Execute_CreateCharCommand_WithSimulatedInput_ShouldCreateCharacterInGame()
    {

        var originalIn = Console.In;
        var originalOut = Console.Out;
        using var stringReader = new StringReader("Паладин\n140\n28\n");
        using var dummyOut = new StringWriter();
        Console.SetIn(stringReader);
        Console.SetOut(dummyOut);

        try
        {
            _displayerMock.Reset();

            _handler.Execute("create-char");

            Assert.Single(_game.Characters);
            Assert.Equal("Паладин", _game.Characters[0].Name);
            Assert.Equal(155, _game.Characters[0].Health);
            Assert.Equal(31, _game.Characters[0].Power);
        }
        finally
        {
            Console.SetIn(originalIn);
            Console.SetOut(originalOut);
        }
    }
}
