using App.CLI.Presenter;
using App.Core.Characters;
using App.Core.Text;
using App.Infra.Data;

namespace App.CLI.Commands;

public class SaveCommand(
    Game game,
    TextDocument doc,
    JsonRepositoryManager repoManager,
    ConsolePresenter presenter) : ICommand
{
    private readonly Game _game = game;
    private readonly TextDocument _doc = doc;
    private readonly JsonRepositoryManager _repoManager = repoManager;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "save";
    public string Description => "зафіксувати зліпок стану в repository.json";

    public void Execute(string[] args)
    {
        var saveName = args.Length > 1 ? args[1] : _presenter.Prompt("Введіть ідентифікатор сейву");
        if (string.IsNullOrWhiteSpace(saveName)) saveName = "Checkpoint";

        var repo = _repoManager.LoadRepository();

        if (!repo.Saves!.TryGetValue("Characters", out var charList))
        {
            charList = [];
            repo.Saves["Characters"] = charList;
        }
        charList.Add(_repoManager.MapToCharacterSave(saveName, _game.Characters));

        if (!repo.Saves.TryGetValue("Documents", out var docList))
        {
            docList = [];
            repo.Saves["Documents"] = docList;
        }
        docList.Add(_repoManager.MapToTextSave(saveName, _doc.Root));

        _repoManager.SaveRepository(repo);
        _presenter.ShowSuccess($"Дані зафіксовано у сховищі під міткою: '{saveName}'");
    }
}
