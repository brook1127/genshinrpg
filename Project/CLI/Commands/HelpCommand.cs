using App.CLI.Presenter;

namespace App.CLI.Commands;

public class HelpCommand(ConsolePresenter presenter) : ICommand
{
    private readonly ConsolePresenter _presenter = presenter;

    public string Name => "help";
    public string Description => "переглянути довідник доступних команд";

    public void Execute(string[] args)
    {
        _presenter.ShowHeader("Довідник команд системи");
        _presenter.ShowMessage("create-char       - створити нового персонажа");
        _presenter.ShowMessage("list-chars        - відобразити збережених персонажів");
        _presenter.ShowMessage("show-doc          - роздрукувати структуру документа");
        _presenter.ShowMessage("add-para <текст>  - вставити новий текстовий абзац");
        _presenter.ShowMessage("save <назва>      - зафіксувати зліпок стану в repository.json");
        _presenter.ShowMessage("load-info         - переглянути реєстр збережень");
        _presenter.ShowMessage("exit              - вийти з програми");
    }
}
