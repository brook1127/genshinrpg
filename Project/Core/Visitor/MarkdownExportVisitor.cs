using System.Text;
using App.Core.Text;

namespace App.Core.Visitor;

public class MarkdownExportVisitor : ITextVisitor
{
    private readonly StringBuilder _sb = new();

    public void Visit(Heading heading)
    {

        var level = Math.Clamp(heading.Rank + 1, 1, 6);
        _sb.AppendLine($"{new string('#', level)} {heading.Name}");
    }

    public void Visit(Paragraph paragraph)
    {
        _sb.AppendLine(paragraph.Content);
        _sb.AppendLine();
    }

    public string GetMarkdown() => _sb.ToString();

    public void Clear() => _sb.Clear();
}
