using App.Core.Text;

namespace App.CLI.Commands;

public class ShowDocCommand(TextDocument doc) : ICommand
{
    private readonly TextDocument _doc = doc;

    public string Name => "show-doc";
    public string Description => "роздрукувати структуру документа";

    public void Execute(string[] args)
    {
        _doc.Print();
    }
}
