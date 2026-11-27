namespace App.Infra.Display;

public class ConsoleDisplayer : IDisplayer
{
    public void Display(string line) => Console.WriteLine(line);

    public void Display(IDisplayable displayable) => Console.WriteLine(displayable.Render());

    public void DisplayInline(string text) => Console.Write(text);
}
