using System.Text;
using App.Core.Text;

namespace App.CLI.Rendering;

public class TextDocRenderer : IRenderer<TextDocument>
{
    public bool CanRender(object target) => target is TextDocument;

    public string Transform(TextDocument doc)
    {
        var sb = new StringBuilder();
        Write(sb, doc.Root, 0);
        return sb.ToString();
    }

    private static void Write(StringBuilder sb, Heading h, int depth)
    {
        var indent = new string(' ', depth * 2);
        sb.AppendLine($"{indent}{h.Name}");
        foreach (var child in h.Children)
        {
            if (child is Heading sub) Write(sb, sub, depth + 1);
            else if (child is Paragraph p) sb.AppendLine($"{indent}  {p.Content}");
        }
    }
}
