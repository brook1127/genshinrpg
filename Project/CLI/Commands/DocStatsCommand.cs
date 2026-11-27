using App.CLI.Presenter;
using App.Core.Text;
using App.Core.Visitor;

namespace App.CLI.Commands;

public class DocStatsCommand(TextDocument doc, ConsolePresenter presenter) : ICommand
{
    private readonly TextDocument _doc = doc;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "doc-stats";
    public string Description => "переглянути статистику документа за допомогою відвідувача (Visitor)";

    public void Execute(string[] args)
    {
        var visitor = new TextStatisticsVisitor();
        _doc.Root.Accept(visitor);

        _presenter.ShowHeader("Статистика структури документа (Visitor)");
        _presenter.ShowMessage($"Заголовків (Heading) : {visitor.HeadingsCount}");
        _presenter.ShowMessage($"Параграфів (Paragraph): {visitor.ParagraphsCount}");
        _presenter.ShowMessage($"Усього слів           : {visitor.TotalWords}");
        _presenter.ShowMessage($"Усього символів       : {visitor.TotalCharacters}");
    }
}
