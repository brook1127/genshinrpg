using System.Text;
using App.CLI.Graphics;
using App.CLI.Rendering;
using App.Core.Catalog;
using App.Core.Characters;
using App.Core.Text;
using App.Core.Visitor;
using App.Infra.Api;
using App.Infra.Data;
using App.Infra.Display;

namespace App.CLI.Strategies;

public class InformationCommandStrategy(
    Game game,
    TextDocument doc,
    IDisplayer displayer,
    ICharacterCatalogProvider? catalogProvider = null,
    IPortraitCacheService? portraitCache = null,
    AppStoragePaths? storagePaths = null) : ICommandStrategy
{
    private readonly CharacterRenderer _charRenderer = new(portraitCache);
    private readonly CharacterTableRenderer _tableRenderer = new();
    private readonly TextDocRenderer _docRenderer = new();
    private readonly CatalogRenderer _catalogRenderer = new(portraitCache);
    private readonly TurnHistoryRenderer _historyRenderer = new();
    private readonly ICharacterCatalogProvider _catalogProvider = catalogProvider ?? new StubGenshinCatalogProvider();
    private readonly IPortraitCacheService? _portraitCache = portraitCache;
    private readonly AppStoragePaths? _storagePaths = storagePaths;

    private static readonly HashSet<string> Selectors = new(StringComparer.OrdinalIgnoreCase)
    {
        "help", "list", "show", "stats", "doc-show",
        "catalog", "catalog-list", "catalog-refresh", "catalog-show",
        "catalog-portrait", "fetch-portrait", "portrait-cache",
        "cache-info", "storage", "storage-info",
        "cache-clear",
        "status", "history"
    };

    public IReadOnlyCollection<string> GetCommandSelectors() => Selectors;

    public bool CanHandle(string commandName) => Selectors.Contains(commandName);

    public CommandResult ExecCommand(string commandName, Args args)
    {
        switch (commandName.ToLowerInvariant())
        {
            case "help": return Help();
            case "list": return List();
            case "show": return Show(args);
            case "stats": return Stats();
            case "doc-show":
                displayer.Display(_docRenderer.Transform(doc));
                return CommandResult.Ok();
            case "catalog":
            case "catalog-list":
                return ListCatalog(args);
            case "catalog-refresh":
                return ListCatalog(args, forceRefresh: true);
            case "catalog-show":
                return ShowCatalogCharacter(args);
            case "catalog-portrait":
            case "fetch-portrait":
            case "portrait-cache":
                return FetchPortrait(args);
            case "cache-info":
            case "storage":
            case "storage-info":
                return ShowCacheAndStorageInfo();
            case "cache-clear":
                return ClearCache(args);
            case "status":
                return ShowStatus(args);
            case "history":
                return ShowHistory();
            default:
                return CommandResult.Fail("Невідома команда");
        }
    }

    private CommandResult Help()
    {
        displayer.Display(
@"Команди:
  list                                 список персонажів у грі
  show <номер або ім'я>                інформація про персонажа
  status <номер або ім'я>              детальний бойовий статус (HP, броня, швидкість, ефекти)
  catalog [--refresh]                  перелік/оновлення персонажів API-каталогу (Genshin JSON)
  catalog-show <id>                    переглянути картку з API-каталогу (з кешем портрета)
  catalog-portrait <id|all> [--refresh] завантажити й буферизувати портрет(и) у локальні файли
  cache-info / storage                 стан локального буфера (портрети, JSON, шлях AppData)
  cache-clear [id] [--all]             очистити кеш портретів (та JSON при --all)
  import-char <id | --file p>          завантажити персонажа з JSON-каталогу в гру
  create                               створити персонажа через діалог
  create --name Ім'я [--hp 100 --power 20 --armor 5 --speed 120 --resist 0.1 --graphic url]
  set-strategy <ім'я> <standard|critical|piercing|magic>
  equip <ім'я> --item назва [--hp 10 --power 2 --armor 3 --speed 10]
  learn <ім'я> --skill назва [--power 30 --type physical|magic]
  heal <ім'я> [--amount 30]
  play                                 інтерактивна покрокова текстова гра
  continue [назва_сейву]               продовжити бій з останнього сейву
  start-battle <p1> <p2>               підготувати та запустити покроковий бій
  next-turn                            перейти до наступного кроку бою
  act <хто> <attack|magic|ability|defend|heal> [кого]
  history                              вивести історію кроків бою
  attack <хто> <кого>                  швидка атака через посередника
  duel <перший> <другий>               автоматична дуель
  save [назва]                         зберегти стан гри, персонажів та документа
  load [назва]                         завантажити збереження (без назви - останній сейв)
  saves                                список збережень (позначено останній сейв)
  delete-save <назва>                  видалити збереження
  export [файл.md]                     експорт документа в markdown
  stats                                статистика документа
  doc-show                             показати документ
  exit                                 вихід (з автозбереженням змін)");
        return CommandResult.Ok();
    }

    private CommandResult List()
    {
        displayer.Display(_tableRenderer.Transform(game.Characters));
        return CommandResult.Ok(data: game.Characters);
    }

    private CommandResult Show(Args args)
    {
        var query = args.GetPositional(0);
        if (string.IsNullOrWhiteSpace(query))
        {
            var msg = "Вкажіть номер або ім'я персонажа.";
            displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var character = game.FindCharacter(query);
        if (character == null)
        {
            var msg = $"Персонажа '{query}' не знайдено.";
            displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        displayer.Display(_charRenderer.Transform(character));
        return CommandResult.Ok(data: character);
    }

    private CommandResult ShowStatus(Args args)
    {
        var query = args.GetPositional(0);
        if (string.IsNullOrWhiteSpace(query))
        {
            var msg = "Вкажіть номер або ім'я персонажа.";
            displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var character = game.FindCharacter(query);
        if (character == null)
        {
            var msg = $"Персонажа '{query}' не знайдено.";
            displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        var report = character.CheckStatus();
        displayer.Display(report.ToString());
        return CommandResult.Ok(report.ToString(), report);
    }

    private CommandResult ListCatalog(Args? args = null, bool forceRefresh = false)
    {
        var shouldRefresh = forceRefresh || (args != null && (args.HasFlag("refresh") || args.HasFlag("force")));
        if (shouldRefresh && _catalogProvider is CachedCatalogProvider cachedCatalog)
        {
            cachedCatalog.ClearCatalogCache();
        }

        var ids = _catalogProvider.GetAvailableIds();
        if (ids.Count == 0)
        {
            displayer.Display(CLIGraphic.FormatWarning("Каталог персонажів порожній."));
            return CommandResult.Ok("Каталог порожній.", ids);
        }

        var sb = new StringBuilder();
        sb.AppendLine("Каталог персонажів (https://genshin.jmp.blue/ JSON):");
        foreach (var id in ids)
        {
            var model = _catalogProvider.GetCharacter(id);
            var isCached = _portraitCache?.HasCachedPortrait(id, "portrait") == true;
            var cacheBadge = _portraitCache != null ? (isCached ? " | [кеш: OK]" : " | [кеш: немає]") : string.Empty;

            if (model != null)
            {
                sb.AppendLine($"  • {model.Id,-10} | {model.Name,-15} | {model.Element,-8} | {model.WeaponType,-9} | {model.RarityStars}{cacheBadge}");
            }
            else
            {
                sb.AppendLine($"  • {id}{cacheBadge}");
            }
        }
        sb.AppendLine("Використовуйте: catalog-show <id>, catalog-portrait <id|all> або import-char <id>");
        displayer.Display(sb.ToString().TrimEnd());
        return CommandResult.Ok("Каталог виведено.", ids);
    }

    private CommandResult ShowCatalogCharacter(Args args)
    {
        var id = args.GetPositional(0) ?? args.GetOption("id");
        if (string.IsNullOrWhiteSpace(id))
        {
            var msg = "Використання: catalog-show <id> (наприклад: catalog-show diluc)";
            displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var model = _catalogProvider.GetCharacter(id);
        if (model == null)
        {
            var msg = $"Персонажа '{id}' не знайдено в каталозі.";
            displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        if (_portraitCache != null && !args.HasFlag("no-cache"))
        {
            var cachedPath = _portraitCache.GetCachedPortraitPath(model.Id, "portrait");
            if (cachedPath != null)
            {
                model.LocalPortraitPath = cachedPath;
            }
            else if (!string.IsNullOrWhiteSpace(model.PortraitUrl))
            {
                var fetch = _portraitCache.GetOrDownloadPortrait(model.Id, model.PortraitUrl, "portrait");
                if (fetch.Success)
                {
                    model.LocalPortraitPath = fetch.LocalFilePath;
                }
            }
        }

        displayer.Display(_catalogRenderer.Transform(model));
        return CommandResult.Ok(model.Name, model);
    }

    private CommandResult FetchPortrait(Args args)
    {
        if (_portraitCache == null)
        {
            var msg = "Сервіс локальної буферизації портретів не підключено.";
            displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var target = args.GetPositional(0) ?? args.GetOption("id");
        var variant = args.GetOption("variant", "portrait") ?? "portrait";
        var customUrl = args.GetOption("url");
        var forceRefresh = args.HasFlag("refresh") || args.HasFlag("force");

        if (string.IsNullOrWhiteSpace(target))
        {
            var msg = "Використання: catalog-portrait <id | ім'я | all> [--variant portrait|icon-big|card] [--url <url>] [--refresh]";
            displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        if (string.Equals(target, "all", StringComparison.OrdinalIgnoreCase))
        {
            var ids = _catalogProvider.GetAvailableIds();
            if (ids.Count == 0)
            {
                var msg = "Каталог порожній.";
                displayer.Display(CLIGraphic.FormatWarning(msg));
                return CommandResult.Fail(msg);
            }

            var results = new List<PortraitFetchResult>();
            foreach (var id in ids)
            {
                var model = _catalogProvider.GetCharacter(id);
                if (model == null) continue;
                var url = ResolveCatalogImageUrl(model, variant);
                var res = _portraitCache.GetOrDownloadPortrait(model.Id, url, variant, forceRefresh);
                results.Add(res);
                ReportPortraitFetch(res);
                if (res.Success && string.Equals(variant, "portrait", StringComparison.OrdinalIgnoreCase))
                {
                    SyncGameCharacterLocalGraphic(model.Name, res.LocalFilePath);
                }
            }

            var okCount = results.Count(r => r.Success);
            var hitCount = results.Count(r => r.Success && r.FromCache);
            var summary = $"Оброблено портретів: {okCount}/{results.Count} (з локального буфера: {hitCount}, завантажено з сервера: {okCount - hitCount}).";
            displayer.Display(okCount > 0 ? CLIGraphic.FormatSuccess(summary) : CLIGraphic.FormatWarning(summary));
            return okCount > 0 ? CommandResult.Ok(summary, results) : CommandResult.Fail(summary, results);
        }

        string targetId;
        string targetUrl;
        string? characterDisplayName = null;

        var catalogModel = _catalogProvider.GetCharacter(target);
        if (catalogModel != null)
        {
            targetId = catalogModel.Id;
            characterDisplayName = catalogModel.Name;
            targetUrl = !string.IsNullOrWhiteSpace(customUrl) ? customUrl : ResolveCatalogImageUrl(catalogModel, variant);
        }
        else
        {
            var gameChar = game.FindCharacter(target);
            if (gameChar != null)
            {
                targetId = gameChar.Name;
                characterDisplayName = gameChar.Name;
                targetUrl = !string.IsNullOrWhiteSpace(customUrl) ? customUrl : gameChar.GraphicUrl;
            }
            else if (!string.IsNullOrWhiteSpace(customUrl))
            {
                targetId = target;
                targetUrl = customUrl;
            }
            else
            {
                var err = $"Персонажа '{target}' не знайдено ні в каталозі, ні в поточній грі.";
                displayer.Display(CLIGraphic.FormatError(err));
                return CommandResult.Fail(err);
            }
        }

        var fetchResult = _portraitCache.GetOrDownloadPortrait(targetId, targetUrl, variant, forceRefresh);
        ReportPortraitFetch(fetchResult);

        if (!fetchResult.Success)
            return CommandResult.Fail(fetchResult.ErrorMessage ?? "Не вдалося завантажити портрет.", fetchResult);

        if (characterDisplayName != null && string.Equals(variant, "portrait", StringComparison.OrdinalIgnoreCase))
            SyncGameCharacterLocalGraphic(characterDisplayName, fetchResult.LocalFilePath);

        return CommandResult.Ok($"Портрет '{targetId}' ({variant}) доступний локально: {fetchResult.LocalFilePath}", fetchResult);
    }

    private void ReportPortraitFetch(PortraitFetchResult res)
    {
        if (res.Success)
        {
            var sourceTag = res.FromCache ? "[БУФЕР / CACHE HIT - 0 запитів до сервера]" : "[СЕРВЕР -> ЛОКАЛЬНИЙ ФАЙЛ]";
            displayer.Display(CLIGraphic.FormatSuccess(
                $"{sourceTag} {res.CharacterId} ({res.Variant}): {res.LocalFilePath} ({res.FileSizeBytes} байт)"));
        }
        else
        {
            displayer.Display(CLIGraphic.FormatWarning(
                $"[ПОМИЛКА КЕШУВАННЯ] {res.CharacterId} ({res.Variant}): {res.ErrorMessage}"));
        }
    }

    private void SyncGameCharacterLocalGraphic(string characterName, string? localPath)
    {
        if (string.IsNullOrWhiteSpace(localPath)) return;
        var ch = game.Characters.FirstOrDefault(c => string.Equals(c.Name, characterName, StringComparison.OrdinalIgnoreCase));
        if (ch != null)
            ch.LocalGraphicPath = localPath;
    }

    private static string ResolveCatalogImageUrl(CatalogCharacterModel model, string variant) =>
        variant.ToLowerInvariant() switch
        {
            "icon" or "icon-big" => model.IconUrl,
            "card" => model.CardUrl,
            _ => model.PortraitUrl
        };

    private CommandResult ShowCacheAndStorageInfo()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== Стан локального сховища та буферизації ===");

        if (_storagePaths != null)
        {
            sb.AppendLine($"  Системна тека даних:  {_storagePaths.BaseDirectory}");
            var repoExists = File.Exists(_storagePaths.RepositoryFilePath);
            var repoSize = repoExists ? new FileInfo(_storagePaths.RepositoryFilePath).Length : 0;
            sb.AppendLine($"  Репозиторій сейвів:   {_storagePaths.RepositoryFilePath} ({(repoExists ? $"{repoSize} байт" : "ще не створено")})");
            sb.AppendLine($"  Тека JSON-каталогу:   {_storagePaths.CatalogCacheDirectory}");
        }

        if (_catalogProvider is CachedCatalogProvider cachedCatalog)
        {
            sb.AppendLine($"  Закешовано JSON:      {cachedCatalog.GetCachedJsonCount()} (влучань у буфер: {cachedCatalog.CacheHits}, запитів до API: {cachedCatalog.ServerRequests})");
        }

        if (_portraitCache != null)
        {
            var stats = _portraitCache.GetStats();
            sb.AppendLine($"  Тека портретів:       {stats.CacheDirectory}");
            sb.AppendLine($"  Локальних портретів:  {stats.CachedFilesCount} файлів, {stats.TotalSizeBytes} байт");
            sb.AppendLine($"  Статистика буфера:    з буфера={stats.CacheHits}, завантажень={stats.ServerDownloads}");

            var entries = _portraitCache.ListCachedPortraits();
            if (entries.Count > 0)
            {
                sb.AppendLine("  Закешовані зображення:");
                foreach (var entry in entries)
                {
                    sb.AppendLine($"    • {entry.CharacterId} [{entry.Variant}] | {entry.FileSizeBytes} байт | {entry.LocalFilePath}");
                }
            }
        }
        else
        {
            sb.AppendLine("  Кеш портретів не підключено.");
        }

        var output = sb.ToString().TrimEnd();
        displayer.Display(output);
        return CommandResult.Ok("Інформацію про сховище та кеш виведено.", _portraitCache?.GetStats());
    }

    private CommandResult ClearCache(Args args)
    {
        var targetId = args.GetPositional(0) ?? args.GetOption("id");
        var clearAllCatalog = args.HasFlag("all");
        int removed = 0;

        if (_portraitCache != null)
        {
            removed += _portraitCache.ClearCache(targetId);
        }

        if (clearAllCatalog && _catalogProvider is CachedCatalogProvider cachedCatalog)
        {
            removed += cachedCatalog.ClearCatalogCache();
        }

        var msg = string.IsNullOrWhiteSpace(targetId)
            ? $"Очищено локальний кеш (видалено файлів: {removed})."
            : $"Очищено кеш для '{targetId}' (видалено файлів: {removed}).";
        displayer.Display(CLIGraphic.FormatSuccess(msg));
        return CommandResult.Ok(msg, removed);
    }

    private CommandResult ShowHistory()
    {
        var rendered = _historyRenderer.Transform(game.Turns);
        displayer.Display(rendered);
        return CommandResult.Ok("Історія кроків.", game.Turns);
    }

    private CommandResult Stats()
    {
        var visitor = new TextStatisticsVisitor();
        doc.Root.Accept(visitor);
        displayer.Display($"Персонажів: {game.Characters.Count}, кроків бою: {game.Turns.Count}");
        displayer.Display($"Заголовків: {visitor.HeadingsCount}, абзаців: {visitor.ParagraphsCount}, слів: {visitor.TotalWords}");
        return CommandResult.Ok();
    }
}
