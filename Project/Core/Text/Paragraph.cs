using App.Core.Visitor;

namespace App.Core.Text;

public class Paragraph(string content) : IText
{
    public string Content { get; } = content;

    public string Render() => Content;

    public void Accept(ITextVisitor visitor)
    {
        visitor.Visit(this);
    }
}
