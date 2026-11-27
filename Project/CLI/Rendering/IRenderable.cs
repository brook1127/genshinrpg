namespace App.CLI.Rendering;

public interface IRenderable<T>
{
    string Render(IRenderer<T> renderer);

    string render(IRenderer<T> renderer) => Render(renderer);
}
