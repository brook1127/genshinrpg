using App.CLI.Presenter;
using App.Core.Characters;
using App.Core.Text;
using App.Infra.Data;

namespace App.CLI.Commands;

public class CommandHandler
{
    private readonly Dictionary<string, ICommand> _commands = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConsolePresenter _presenter;

    public IReadOnlyDictionary<string, ICommand> Commands => _commands;

    public CommandHandler(
        Game game,
        TextDocument doc,
        JsonRepositoryManager repoManager,
        ConsolePresenter presenter)
    {
        _presenter = presenter;

        RegisterCommand(new HelpCommand(presenter));
        RegisterCommand(new CreateCharCommand(game, presenter));
        RegisterCommand(new ListCharsCommand(game, presenter));
        RegisterCommand(new ShowDocCommand(doc));
        RegisterCommand(new AddParagraphCommand(doc, presenter));
        RegisterCommand(new SaveCommand(game, doc, repoManager, presenter));
        RegisterCommand(new LoadInfoCommand(repoManager, presenter));

        RegisterCommand(new AttackCharCommand(game, presenter));
        RegisterCommand(new DocStatsCommand(doc, presenter));
    }

    public void RegisterCommand(ICommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _commands[command.Name] = command;
    }

    public void Execute(string commandLine)
    {
        var parts = commandLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return;

        var cmd = parts[0].ToLower();

        if (_commands.TryGetValue(cmd, out var command))
        {
            command.Execute(parts);
        }
        else
        {
            _presenter.ShowWarning($"Команду '{cmd}' не розпізнано. Введіть 'help' для переліку опцій.");
        }
    }
}
