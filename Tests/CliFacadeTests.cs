using App.CLI;
using App.CLI.Rendering;
using App.CLI.Strategies;
using App.Core.Characters;
using Moq;

namespace Tests.CLI;

public class CliFacadeTests
{
    private readonly Mock<App.Infra.Display.IDisplayer> _mockDisplayer = new();

    [Fact]
    public void ExecCommand_EmptyString_ReturnsFail()
    {
        var cli = new App.CLI.CLI(_mockDisplayer.Object);

        var result = cli.ExecCommand("  ");

        Assert.False(result.Success);
    }

    [Fact]
    public void ExecCommand_UnknownCommand_DisplaysWarningAndReturnsFail()
    {
        var cli = new App.CLI.CLI(_mockDisplayer.Object);

        var result = cli.ExecCommand("unsupported-command");

        Assert.False(result.Success);
        _mockDisplayer.Verify(d => d.Display(It.Is<string>(s => s.Contains("не розпізнано"))), Times.Once);
    }

    [Fact]
    public void ExecCommand_RegisteredStrategy_ExecutesSuccessfully()
    {
        var mockStrategy = new Mock<ICommandStrategy>();
        mockStrategy.Setup(s => s.CanHandle("test-cmd")).Returns(true);
        mockStrategy.Setup(s => s.ExecCommand("test-cmd", It.IsAny<Args>()))
            .Returns(CommandResult.Ok("Виконано успішно."));

        var cli = new App.CLI.CLI(_mockDisplayer.Object);
        cli.UseStrategy(mockStrategy.Object);

        var result = cli.ExecCommand("test-cmd --foo bar");

        Assert.True(result.Success);
        Assert.Equal("Виконано успішно.", result.Message);
        mockStrategy.Verify(s => s.ExecCommand("test-cmd", It.Is<Args>(a => a.GetOption("foo", null) == "bar")), Times.Once);
    }

    [Fact]
    public void Display_WithRenderer_CallsTransformAndDisplays()
    {
        var mockRenderer = new Mock<IRenderer<Character>>();
        var character = new Character("Герой", 100, 20);
        mockRenderer.Setup(r => r.CanRender(character)).Returns(true);
        mockRenderer.Setup(r => r.Transform(character)).Returns("КАРТКА_ГЕРОЯ");

        var cli = new App.CLI.CLI(_mockDisplayer.Object);
        cli.Display(character, mockRenderer.Object);

        _mockDisplayer.Verify(d => d.Display("КАРТКА_ГЕРОЯ"), Times.Once);
    }

    [Fact]
    public void Display_WithRenderable_DelegatesRenderToRenderer()
    {
        var mockRenderer = new Mock<IRenderer<Character>>();
        var character = new Character("Герой", 100, 20);
        mockRenderer.Setup(r => r.Transform(character)).Returns("RENDERABLE_OUTPUT");

        var cli = new App.CLI.CLI(_mockDisplayer.Object);
        cli.Display((IRenderable<Character>)character, mockRenderer.Object);

        _mockDisplayer.Verify(d => d.Display("RENDERABLE_OUTPUT"), Times.Once);
    }

    [Fact]
    public void DirectMethodNames_useStrategy_execCommand_WorkCorrectly()
    {
        var mockStrategy = new Mock<ICommandStrategy>();
        mockStrategy.Setup(s => s.CanHandle("ping")).Returns(true);
        mockStrategy.Setup(s => s.ExecCommand("ping", It.IsAny<Args>())).Returns(CommandResult.Ok("pong"));

        var cli = new App.CLI.CLI(_mockDisplayer.Object);
        cli.useStrategy(mockStrategy.Object);

        var res = cli.execCommand("ping");

        Assert.True(res.Success);
        Assert.Equal("pong", res.Message);
    }
}
