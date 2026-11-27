using App.Infra.Display;

namespace App.CLI.Presenter;

public class ConsolePresenter(IDisplayer displayer)
{
    private readonly IDisplayer _displayer = displayer;

    public void ShowMessage(string message) => _displayer.Display($"  {message}");

    public void ShowSuccess(string message) => _displayer.Display($"  [Успіх] {message}");

    public void ShowWarning(string message) => _displayer.Display($"  [Увага] {message}");

    public void ShowHeader(string title)
    {
        _displayer.Display("");
        _displayer.Display($"// --- {title.ToUpper()} --- //");
    }

    public string Prompt(string label)
    {
        Console.Write($"\n[{label}] > ");
        return Console.ReadLine()?.Trim() ?? string.Empty;
    }
}
