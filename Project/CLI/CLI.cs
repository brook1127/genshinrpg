using App.CLI.Graphics;
using App.CLI.Rendering;
using App.CLI.Strategies;
using App.Infra.Display;

namespace App.CLI;

public class CLI
{
    private readonly List<ICommandStrategy> _strategies = [];
    private readonly ArgParser _argParser;
    private readonly IDisplayer _displayer;
    private readonly Func<string> _inputReader;
    private bool _isRunning = false;

    public IReadOnlyList<ICommandStrategy> Strategies => _strategies;
    public ArgParser Parser => _argParser;
    public event Action<string, CommandResult>? CommandExecuted;

    public CLI(
        IDisplayer displayer,
        ArgParser? argParser = null,
        Func<string>? inputReader = null)
    {
        _displayer = displayer ?? throw new ArgumentNullException(nameof(displayer));
        _argParser = argParser ?? new ArgParser();
        _inputReader = inputReader ?? (() => Console.ReadLine() ?? "exit");
    }

    public void UseStrategy(ICommandStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        _strategies.Add(strategy);
    }

    public void useStrategy(ICommandStrategy strategy) => UseStrategy(strategy);

    public CommandResult ExecCommand(string rawCommand)
    {
        if (string.IsNullOrWhiteSpace(rawCommand))
            return CommandResult.Fail("Введено порожню команду.");

        var parsedArgs = _argParser.Parse(rawCommand);

        foreach (var strategy in _strategies)
        {
            if (strategy.CanHandle(parsedArgs.CommandName))
            {
                var result = strategy.ExecCommand(parsedArgs.CommandName, parsedArgs);
                CommandExecuted?.Invoke(parsedArgs.CommandName, result);
                return result;
            }
        }

        var notFoundMsg = $"Команду '{parsedArgs.CommandName}' не розпізнано. Введіть 'help' для переліку всіх доступних команд.";
        _displayer.Display(CLIGraphic.FormatWarning(notFoundMsg));
        return CommandResult.Fail(notFoundMsg);
    }

    public CommandResult execCommand(string rawCommand) => ExecCommand(rawCommand);

    public void Display<T>(T item, IRenderer<T> renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        if (renderer.CanRender(item!))
        {
            _displayer.Display(renderer.Transform(item));
        }
    }

    public void Display<T>(IRenderable<T> item, IRenderer<T> renderer)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(renderer);
        _displayer.Display(item.Render(renderer));
    }

    public void display<T>(IRenderer<T> renderer, T item) => Display(item, renderer);

    public void Run()
    {
        _isRunning = true;
        _displayer.Display("Введіть help для списку команд, exit для виходу.");

        while (_isRunning)
        {
            _displayer.DisplayInline("> ");
            var input = _inputReader();

            if (input == null) break;
            var trimmed = input.Trim();

            if (string.Equals(trimmed, "exit", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "quit", StringComparison.OrdinalIgnoreCase))
            {
                _isRunning = false;
                break;
            }

            if (string.IsNullOrWhiteSpace(trimmed))
                continue;

            ExecCommand(trimmed);
        }

    }

    public void Stop()
    {
        _isRunning = false;
    }
}
