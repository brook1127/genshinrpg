using App.Core.Text;

namespace App.Core.Visitor;

public interface ITextVisitor
{
    void Visit(Heading heading);
    void Visit(Paragraph paragraph);
}
