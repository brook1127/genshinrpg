using App.Infra.Display;

namespace App.Core.Text;

public class TextDocument(string title, IDisplayer displayer)
{
    private readonly IDisplayer _displayer = displayer;
    public Heading Root { get; private set; } = new(title, 0);
    public string Title => Root.Name;

    public void RestoreFrom(Heading restoredRoot)
    {
        ArgumentNullException.ThrowIfNull(restoredRoot);
        Root = restoredRoot;
    }

    public void Print()
    {
        _displayer.Display("--- Структура та зміст документа ---");
        _displayer.Display(Root);
        _displayer.Display("------------------------------------");
    }
}
