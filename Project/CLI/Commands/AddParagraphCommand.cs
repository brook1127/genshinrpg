using App.CLI.Presenter;
using App.Core.Text;

namespace App.CLI.Commands;

public class AddParagraphCommand(TextDocument doc, ConsolePresenter presenter) : ICommand
{
    private readonly TextDocument _doc = doc;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "add-para";
    public string Description => "вставити новий текстовий абзац";

    public void Execute(string[] args)
    {
        var content = string.Join(" ", args.Skip(1));
        if (string.IsNullOrWhiteSpace(content))
            content = _presenter.Prompt("Текст абзацу");

        _doc.Root.Add(new Paragraph(content));
        _presenter.ShowSuccess("Абзац успішно додано до документа.");
    }
}
