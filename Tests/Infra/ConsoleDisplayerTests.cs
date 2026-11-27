using App.Infra.Display;
using Xunit;

namespace Tests.Infra.Display;

public class ConsoleDisplayerTests
{
    [Fact]
    public void Display_String_ShouldWriteToConsole()
    {

        var displayer = new ConsoleDisplayer();
        var originalOut = Console.Out;
        using var stringWriter = new StringWriter();
        Console.SetOut(stringWriter);

        try
        {

            displayer.Display("Тестовий вивід у консоль");

            var output = stringWriter.ToString();
            Assert.Contains("Тестовий вивід у консоль", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public void Display_Displayable_ShouldRenderAndWriteToConsole()
    {

        var displayer = new ConsoleDisplayer();
        var dummy = new DummyDisplayable("Картка об'єкта");
        var originalOut = Console.Out;
        using var stringWriter = new StringWriter();
        Console.SetOut(stringWriter);

        try
        {

            displayer.Display(dummy);

            var output = stringWriter.ToString();
            Assert.Contains("Картка об'єкта", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
