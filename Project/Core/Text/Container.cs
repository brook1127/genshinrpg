using App.Core.Visitor;

namespace App.Core.Text;

public abstract class Container(string name, Container? parent = null) : IText
{
    protected readonly string _name = name;
    protected readonly Container? _parent = parent;
    protected readonly List<IText> _children = [];

    public string Name => _name;
    public Container? Parent => _parent;
    public IReadOnlyList<IText> Children => _children;

    public virtual void Add(IText child) => _children.Add(child);

    public virtual void ClearChildren() => _children.Clear();

    public virtual void ReplaceChildren(IEnumerable<IText> children)
    {
        _children.Clear();
        _children.AddRange(children);
    }

    public abstract string Render();

    public abstract void Accept(ITextVisitor visitor);
}
