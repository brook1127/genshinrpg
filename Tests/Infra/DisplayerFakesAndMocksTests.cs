using App.Infra.Display;
using Tests.Mocks;
using Xunit;

namespace Tests.Infra.Display;

public class DummyDisplayable(string text) : IDisplayable
{
    public string Render() => text;
}

public class DisplayerFakesAndMocksTests
{
    [Fact]
    public void DisplayerFake_Calls_ShouldNotThrow()
    {

        var fake = new DisplayerFake();
        var dummy = new DummyDisplayable("test");

        fake.Display("Some line");
        fake.Display(dummy);
    }

    [Fact]
    public void DisplayerStub_WhenBadLinePassed_ShouldThrowException()
    {

        const string badLine = "BAD_LINE";
        var stub = new DisplayerStub(badLine);

        var ex = Assert.Throws<Exception>(() => stub.Display(badLine));
        Assert.Equal("This is a bad line!", ex.Message);

        stub.Display("Good line");
    }

    [Fact]
    public void DisplayerMock_ShouldRecordCallsAndReset()
    {

        var mock = new DisplayerMock();
        var dummy = new DummyDisplayable("Card");

        mock.Display("Line 1");
        mock.Display("Line 2");
        mock.Display(dummy);

        Assert.Equal(2, mock.DisplayLineCount);
        Assert.Equal(1, mock.DisplayCount);
        Assert.Equal(new[] { "Line 1", "Line 2" }, mock.Lines);
        Assert.Same(dummy, mock.Displayables[0]);

        mock.Reset();

        Assert.Equal(0, mock.DisplayLineCount);
        Assert.Equal(0, mock.DisplayCount);
        Assert.Empty(mock.Lines);
        Assert.Empty(mock.Displayables);
    }
}
