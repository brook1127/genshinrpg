using App.CLI.Presenter;
using App.Infra.Data;

namespace App.CLI.Commands;

public class LoadInfoCommand(JsonRepositoryManager repoManager, ConsolePresenter presenter) : ICommand
{
    private readonly JsonRepositoryManager _repoManager = repoManager;
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "load-info";
    public string Description => "переглянути реєстр збережень";

    public void Execute(string[] args)
    {
        var repo = _repoManager.LoadRepository();
        _presenter.ShowHeader("Метадані локального репозиторію");
        _presenter.ShowMessage($"Остання зміна: {repo.LastModified.ToLocalTime():yyyy-MM-dd HH:mm:ss}");

        if (repo.Saves == null || repo.Saves.Count == 0)
        {
            _presenter.ShowWarning("Репозиторій наразі порожній.");
            return;
        }

        foreach (var kvp in repo.Saves)
        {
            _presenter.ShowMessage($"Категорія [{kvp.Key}]: записів — {kvp.Value.Count}");
            foreach (var s in kvp.Value)
            {
                _presenter.ShowMessage($"  • Збереження: '{s.SaveName}' [{s.LastModified.ToLocalTime():HH:mm:ss}] | Тип: {s.GetType().Name}");
            }
        }
    }
}
