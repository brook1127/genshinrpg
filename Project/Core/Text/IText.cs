using App.Core.Visitor;
using App.Infra.Display;

namespace App.Core.Text;

public interface IText : IDisplayable
{

    void Accept(ITextVisitor visitor);
}
