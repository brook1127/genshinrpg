namespace App.CLI.Strategies;

public interface ICommandStrategy
{

    IReadOnlyCollection<string> GetCommandSelectors();

    bool CanHandle(string commandName);

    CommandResult ExecCommand(string commandName, Args args);

    IReadOnlyCollection<string> getCommandSelectors() => GetCommandSelectors();
    bool canHandle(string commandName) => CanHandle(commandName);
    CommandResult execCommand(string commandName, Args args) => ExecCommand(commandName, args);
}
