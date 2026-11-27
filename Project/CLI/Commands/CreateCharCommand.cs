using App.CLI.Presenter;
using App.Core.Characters;

namespace App.CLI.Commands;

public class CreateCharCommand(Game game, ConsolePresenter presenter) : ICommand
{
    private readonly Game _game = game;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "create-char";
    public string Description => "створити нового персонажа";

    public void Execute(string[] args)
    {
        var name = _presenter.Prompt("Ім'я персонажа");
        if (string.IsNullOrWhiteSpace(name)) return;

        double.TryParse(_presenter.Prompt("Здоров'я HP (база: 100)"), out double hp);
        if (hp <= 0) hp = 100;

        double.TryParse(_presenter.Prompt("Сила атаки (база: 20)"), out double power);
        if (power <= 0) power = 20;

        _game.CreateCharacter(
            name,
            hp,
            power,
            0.10,
            abilities: [new Ability("Тіньовий випад", 28)],
            items: [new Item("Амулет стійкості", 15, 3)]
        );
    }
}
