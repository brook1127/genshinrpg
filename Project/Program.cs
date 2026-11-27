using System.Text;
using App.Infra.Display;
using App.Infra.Session;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var customDataDir = RpgAppSession.ParseDataDirArgument(args, out var cliArgs);
IDisplayer displayer = new ConsoleDisplayer();
var session = new RpgAppSession(displayer, customDataDir);

if (cliArgs.Count > 0 && !cliArgs.Contains("--interactive") && !cliArgs.Contains("-i") && !cliArgs.Contains("--dialog"))
{
    var rawCommand = string.Join(" ", cliArgs.Select(a => a.Contains(' ') ? $"\"{a}\"" : a));
    var result = session.Cli.ExecCommand(rawCommand);
    session.AutoSaveIfDirty();
    Environment.Exit(result.Success ? 0 : 1);
}
else
{
    displayer.Display("Консольний додаток. Команда help показує список команд.");
    session.Cli.Run();
    session.AutoSaveIfDirty();
}
