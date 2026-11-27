using App.Infra.Display;

namespace Tests.Mocks;

public class DisplayerFake : IDisplayer
{
    public void Display(string line) { }
    public void Display(IDisplayable displayable) { }
}

public class DisplayerStub : IDisplayer
{
    private readonly string _badLine;
    private readonly IDisplayable? _badDisplayable;

    public DisplayerStub(string badLine, IDisplayable? badDisplayable = null)
    {
        _badLine = badLine;
        _badDisplayable = badDisplayable;
    }

    public void Display(string line)
    {
        if (_badLine == line)
            throw new Exception("This is a bad line!");
    }

    public void Display(IDisplayable displayable)
    {
        if (_badDisplayable == displayable)
            throw new Exception("This is a bad displayable!");
    }
}

public class DisplayerMock : IDisplayer
{
    public int DisplayLineCount { get; private set; } = 0;
    public int DisplayCount { get; private set; } = 0;
    public List<string> Lines { get; } = new();
    public List<IDisplayable> Displayables { get; } = new();

    public void Reset()
    {
        DisplayCount = 0;
        DisplayLineCount = 0;
        Lines.Clear();
        Displayables.Clear();
    }

    public void Display(string line)
    {
        DisplayLineCount++;
        Lines.Add(line);
    }

    public void Display(IDisplayable displayable)
    {
        DisplayCount++;
        Displayables.Add(displayable);
    }
}
