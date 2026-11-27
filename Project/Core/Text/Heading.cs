using System.Text;
using App.Core.Visitor;

namespace App.Core.Text;

public class Heading(string name, int rank, Container? parent = null) : Container(name, parent)
{
    private readonly int _rank = rank;

    public int Rank => _rank;

    public override string Render()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"{new string('\t', _rank)}§ {_name}");
        foreach (var child in _children)
        {
            if (child is Container)
                sb.Append($"{new string('\t', _rank + 1)}{child.Render()}");
            else
                sb.AppendLine($"{new string('\t', _rank + 1)}{child.Render()}");
        }
        return sb.ToString();
    }

    public override void Accept(ITextVisitor visitor)
    {
        visitor.Visit(this);
        foreach (var child in _children)
        {
            child.Accept(visitor);
        }
    }
}
