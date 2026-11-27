using System.Text;
using App.Infra.Display;

namespace Genshin.Gui.Services;

public sealed class GuiDisplayer : IDisplayer
{
    private const int MaxStoredChars = 120_000;

    private readonly IUiDispatcher _dispatcher;
    private readonly StringBuilder _buffer = new();
    private readonly object _sync = new();

    public event Action<string>? OutputUpdated;

    public GuiDisplayer(IUiDispatcher dispatcher)
    {
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
    }

    public string CurrentText
    {
        get
        {
            lock (_sync)
            {
                return _buffer.ToString();
            }
        }
    }

    public void Display(string line)
    {
        AppendText((line ?? string.Empty) + Environment.NewLine);
    }

    public void Display(IDisplayable displayable)
    {
        if (displayable == null) return;
        Display(displayable.Render());
    }

    public void DisplayInline(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        AppendText(text);
    }

    public void Clear()
    {
        string snapshot;
        lock (_sync)
        {
            _buffer.Clear();
            snapshot = string.Empty;
        }
        _dispatcher.Invoke(() => OutputUpdated?.Invoke(snapshot));
    }

    private void AppendText(string text)
    {
        string snapshot;
        lock (_sync)
        {
            _buffer.Append(text);
            if (_buffer.Length > MaxStoredChars)
            {
                var trimLen = _buffer.Length - MaxStoredChars;
                _buffer.Remove(0, trimLen);
            }
            snapshot = _buffer.ToString();
        }

        _dispatcher.Invoke(() => OutputUpdated?.Invoke(snapshot));
    }
}
