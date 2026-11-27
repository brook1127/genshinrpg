using App.CLI.Presenter;
using App.Core.Characters;

namespace App.CLI.Commands;

public class AttackCharCommand(Game game, ConsolePresenter presenter) : ICommand
{
    private readonly Game _game = game;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "attack";
    public string Description => "attack <атакуючий> <ціль> - виконати атаку через посередника";

    public void Execute(string[] args)
    {
        if (args.Length < 3)
        {
            _presenter.ShowWarning("Недостатньо параметрів. Використання: attack <ім'я_атакуючого> <ім'я_цілі>");
            return;
        }

        var attackerName = args[1];
        var targetName = args[2];

        var attacker = _game.Characters.FirstOrDefault(c => c.Name.Equals(attackerName, StringComparison.OrdinalIgnoreCase));
        var target = _game.Characters.FirstOrDefault(c => c.Name.Equals(targetName, StringComparison.OrdinalIgnoreCase));

        if (attacker == null)
        {
            _presenter.ShowWarning($"Атакуючого персонажа '{attackerName}' не знайдено.");
            return;
        }

        if (target == null)
        {
            _presenter.ShowWarning($"Цільового персонажа '{targetName}' не знайдено.");
            return;
        }

        attacker.Attack(target);
        _presenter.ShowSuccess($"Атаку успішно здійснено. Залишок HP цілі {target.Name}: {target.Health:F1}");
    }
}
