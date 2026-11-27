using App.CLI.Presenter;
using Tests.Mocks;
using Xunit;

namespace Tests.CLI.Presenter;

public class ConsolePresenterTests
{
    [Fact]
    public void ShowMessage_ShouldFormatAndForwardToDisplayer()
    {

        var mock = new DisplayerMock();
        var presenter = new ConsolePresenter(mock);

        presenter.ShowMessage("Привіт світ");

        Assert.Single(mock.Lines);
        Assert.Equal("  Привіт світ", mock.Lines[0]);
    }

    [Fact]
    public void ShowSuccess_ShouldPrefixWithSuccessTag()
    {

        var mock = new DisplayerMock();
        var presenter = new ConsolePresenter(mock);

        presenter.ShowSuccess("Операція успішна");

        Assert.Single(mock.Lines);
        Assert.Equal("  [Успіх] Операція успішна", mock.Lines[0]);
    }

    [Fact]
    public void ShowWarning_ShouldPrefixWithWarningTag()
    {

        var mock = new DisplayerMock();
        var presenter = new ConsolePresenter(mock);

        presenter.ShowWarning("Увага, помилка");

        Assert.Single(mock.Lines);
        Assert.Equal("  [Увага] Увага, помилка", mock.Lines[0]);
    }

    [Fact]
    public void ShowHeader_ShouldDisplayUppercaseHeader()
    {

        var mock = new DisplayerMock();
        var presenter = new ConsolePresenter(mock);

        presenter.ShowHeader("Головне меню");

        Assert.Equal(2, mock.Lines.Count);
        Assert.Equal("", mock.Lines[0]);
        Assert.Equal("// --- ГОЛОВНЕ МЕНЮ --- //", mock.Lines[1]);
    }

    [Fact]
    public void Prompt_ShouldReadInputFromConsole()
    {

        var mock = new DisplayerMock();
        var presenter = new ConsolePresenter(mock);

        var originalIn = Console.In;
        using var stringReader = new StringReader("Введене значення\n");
        Console.SetIn(stringReader);

        try
        {

            var result = presenter.Prompt("Введіть ім'я");

            Assert.Equal("Введене значення", result);
        }
        finally
        {
            Console.SetIn(originalIn);
        }
    }
}
