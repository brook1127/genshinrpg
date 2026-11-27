namespace App.CLI.Rendering;

public interface IRenderer<in T>
{

    bool CanRender(object target);

    string Transform(T item);

    bool canRender(object target) => CanRender(target);
    string transform(T item) => Transform(item);
}
