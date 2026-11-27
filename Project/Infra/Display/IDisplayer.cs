namespace App.Infra.Display;

public interface IDisplayer
{
    void Display(string line);
    void Display(IDisplayable displayable);
    void DisplayInline(string text) => Console.Write(text);
}
