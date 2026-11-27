using System.Collections.Concurrent;

namespace Genshin.Gui.Services;

public sealed class GuiInputChannel : IDisposable
{
    private readonly BlockingCollection<string> _queue = new();
    private readonly CancellationTokenSource _cts = new();
    private volatile bool _isWaiting;

    public bool IsWaitingForInput => _isWaiting;

    public event Action<bool>? WaitingStateChanged;

    public string ReadLine()
    {
        _isWaiting = true;
        WaitingStateChanged?.Invoke(true);
        try
        {
            return _queue.Take(_cts.Token);
        }
        finally
        {
            _isWaiting = false;
            WaitingStateChanged?.Invoke(false);
        }
    }

    public void SubmitInput(string input)
    {
        if (_cts.IsCancellationRequested)
            return;

        _queue.Add(input ?? string.Empty);
    }

    public void CancelPending()
    {
        if (!_cts.IsCancellationRequested)
        {
            _cts.Cancel();
        }
    }

    public void Dispose()
    {
        CancelPending();
        _queue.Dispose();
        _cts.Dispose();
    }
}
