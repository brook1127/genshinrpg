using System.Text;
using App.CLI.Graphics;
using App.Core.Characters;
using App.Core.Text;
using App.Core.Visitor;
using App.Infra.Data;
using App.Infra.Display;

namespace App.CLI.Strategies;

public class InfrastructureCommandStrategy(
    Game game,
    TextDocument doc,
    JsonRepositoryManager repoManager,
    IDisplayer displayer) : ICommandStrategy
{
    private readonly Game _game = game;
    private readonly TextDocument _doc = doc;
    private readonly JsonRepositoryManager _repoManager = repoManager;
    private readonly IDisplayer _displayer = displayer;

    private static readonly HashSet<string> Selectors = new(StringComparer.OrdinalIgnoreCase)
    {
        "save", "persist",
        "load", "restore",
        "saves", "list-saves",
        "delete-save", "remove-save",
        "export"
    };

    public IReadOnlyCollection<string> GetCommandSelectors() => Selectors;

    public bool CanHandle(string commandName) => Selectors.Contains(commandName);

    public CommandResult ExecCommand(string commandName, Args args)
    {
        var cmd = commandName.ToLowerInvariant();
        switch (cmd)
        {
            case "save":
            case "persist":
                return SaveState(args);

            case "load":
            case "restore":
                return LoadState(args);

            case "saves":
            case "list-saves":
                return ListSaves();

            case "delete-save":
            case "remove-save":
                return DeleteSave(args);

            case "export":
                return ExportData(args);

            default:
                return CommandResult.Fail($"Невідома команда інфраструктурної стратегії: {cmd}");
        }
    }

    private CommandResult SaveState(Args args)
    {
        var saveName = args.GetPositional(0) ?? args.GetOption("name") ?? $"Checkpoint-{DateTime.Now:yyyyMMdd-HHmmss}";
        var config = _game.ExportCurrentConfig(saveName);
        _repoManager.SaveFullState(saveName, config, _doc.Root);

        var msg = $"Дані успішно збережено у знімок '{saveName}' ({_game.Characters.Count} персонажів, {_game.Turns.Count} кроків бою) -> {_repoManager.FilePath}.";
        _displayer.Display(CLIGraphic.FormatSuccess(msg));
        return CommandResult.Ok(msg, saveName);
    }

    private CommandResult LoadState(Args args)
    {
        var saveName = args.GetPositional(0) ?? args.GetOption("name");
        var repo = _repoManager.LoadRepository();

        if (repo.Saves == null || repo.Saves.Count == 0)
        {
            var msg = "Сховище порожнє. Збережених знімків не виявлено.";
            _displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        if (string.IsNullOrWhiteSpace(saveName))
        {
            saveName = _repoManager.GetLastSaveName();
            if (string.IsNullOrWhiteSpace(saveName) && repo.Saves.TryGetValue("Characters", out var cList) && cList.Count > 0)
            {
                saveName = cList.OfType<CharacterSave>()
                    .OrderByDescending(s => s.LastModified)
                    .FirstOrDefault()?.SaveName;
            }
        }

        if (string.IsNullOrWhiteSpace(saveName))
        {
            var msg = "Не вдалося визначити знімок для завантаження. Використовуйте 'saves' для списку.";
            _displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var loadedConfig = _repoManager.LoadGameState(saveName);
        if (loadedConfig == null)
        {
            var msg = $"Знімок із назвою '{saveName}' не знайдено.";
            _displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        _game.StartGame(loadedConfig);

        var restoredRoot = _repoManager.LoadTextHeading(saveName);
        if (restoredRoot != null)
        {
            _doc.RestoreFrom(restoredRoot);
        }

        _repoManager.SetLastSaveName(saveName);

        var successMsg = $"Успішно завантажено стан '{saveName}': відновлено {_game.Characters.Count} персонажів та {_game.Turns.Count} кроків бою.";
        _displayer.Display(CLIGraphic.FormatSuccess(successMsg));
        if (_game.CanResumeBattle())
        {
            var (player, opponent) = _game.GetActiveBattleFighters();
            _displayer.Display(CLIGraphic.FormatWarning($"Знайдено активний бій: {player!.Name} vs {opponent!.Name}. Введіть 'continue' для продовження."));
        }
        return CommandResult.Ok(successMsg, loadedConfig);
    }

    private CommandResult ListSaves()
    {
        var repo = _repoManager.LoadRepository();
        if (repo.Saves == null || repo.Saves.Count == 0)
        {
            _displayer.Display(CLIGraphic.FormatWarning($"У репозиторії ({_repoManager.FilePath}) немає збережених знімків."));
            return CommandResult.Ok("Немає сейвів.");
        }

        var lastSave = _repoManager.GetLastSaveName();
        var sb = new StringBuilder();
        sb.AppendLine($"Збереження (файл: {_repoManager.FilePath}):");

        if (repo.Saves.TryGetValue("GameStates", out var stateSaves) && stateSaves.Count > 0)
        {
            foreach (var save in stateSaves.OfType<GameStateSave>().OrderByDescending(s => s.LastModified))
            {
                var count = save.Roster?.Characters?.Count ?? 0;
                var lastTag = string.Equals(save.SaveName, lastSave, StringComparison.OrdinalIgnoreCase)
                    ? " [ОСТАННІЙ СЕЙВ]"
                    : string.Empty;
                var battleTag = save.IsTurnBasedActive && !string.IsNullOrWhiteSpace(save.PlayerName) && !string.IsNullOrWhiteSpace(save.OpponentName)
                    ? $" | активний бій: {save.PlayerName} vs {save.OpponentName}"
                    : string.Empty;
                sb.AppendLine($"  [Стан гри] {save.SaveName}{lastTag} (персонажів: {count}, кроків: {save.Turns.Count}, {save.LastModified.ToLocalTime():yyyy-MM-dd HH:mm:ss}{battleTag})");
            }
        }

        if (repo.Saves.TryGetValue("Characters", out var charSaves))
        {
            var gameStateNames = repo.Saves.TryGetValue("GameStates", out var gs)
                ? gs.Select(s => s.SaveName).Where(n => !string.IsNullOrWhiteSpace(n)).ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string?>(StringComparer.OrdinalIgnoreCase);

            foreach (var save in charSaves.OfType<CharacterSave>())
            {
                if (gameStateNames.Contains(save.SaveName))
                    continue;

                var count = save.Characters?.Count ?? 0;
                sb.AppendLine($"  [Персонажі] {save.SaveName} (персонажів: {count}, {save.LastModified.ToLocalTime():yyyy-MM-dd HH:mm:ss})");
            }
        }

        _displayer.Display(sb.ToString().TrimEnd());
        return CommandResult.Ok("Список сейвів виведено.");
    }

    private CommandResult DeleteSave(Args args)
    {
        var saveName = args.GetPositional(0) ?? args.GetOption("name");
        if (string.IsNullOrWhiteSpace(saveName))
        {
            var warn = "Використання: delete-save <назва>";
            _displayer.Display(CLIGraphic.FormatWarning(warn));
            return CommandResult.Fail(warn);
        }

        if (!_repoManager.DeleteSave(saveName))
        {
            var err = $"Знімок '{saveName}' не знайдено.";
            _displayer.Display(CLIGraphic.FormatError(err));
            return CommandResult.Fail(err);
        }

        var ok = $"Знімок '{saveName}' видалено зі сховища.";
        _displayer.Display(CLIGraphic.FormatSuccess(ok));
        return CommandResult.Ok(ok, saveName);
    }

    private CommandResult ExportData(Args args)
    {
        var format = args.GetOption("format", "markdown");
        var filePath = args.GetOption("file") ?? args.GetPositional(0) ?? "export_document.md";

        if (string.Equals(format, "markdown", StringComparison.OrdinalIgnoreCase) || string.Equals(format, "md", StringComparison.OrdinalIgnoreCase))
        {
            var visitor = new MarkdownExportVisitor();
            _doc.Root.Accept(visitor);
            var mdContent = visitor.GetMarkdown();
            File.WriteAllText(filePath, mdContent);

            var okMsg = $"Документ успішно експортовано у файл '{filePath}' (патерн Visitor).";
            _displayer.Display(CLIGraphic.FormatSuccess(okMsg));
            return CommandResult.Ok(okMsg, filePath);
        }

        var err = $"Формат '{format}' не підтримується. Використовуйте 'markdown'.";
        _displayer.Display(CLIGraphic.FormatError(err));
        return CommandResult.Fail(err);
    }
}
