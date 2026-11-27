using App.CLI.Presenter;
using App.Core.Characters;

namespace App.CLI.Commands;

public class ListCharsCommand(Game game, ConsolePresenter presenter) : ICommand
{
    private readonly Game _game = game;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "list-chars";
    public string Description => "відобразити збережених персонажів";

    public void Execute(string[] args)
    {
        _presenter.ShowHeader("Реєстр активних персонажів");
        if (_game.Characters.Count == 0)
        {
            _presenter.ShowWarning("У реєстрі ще немає персонажів.");
            return;
        }

        foreach (var c in _game.Characters)
            _presenter.ShowMessage(new CharacterDto(c).Render());
    }
}
