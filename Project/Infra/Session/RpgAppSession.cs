using App.CLI.Dialog;
using App.CLI.Strategies;
using App.Core.Catalog;
using App.Core.Characters;
using App.Core.Combat;
using App.Core.Observer;
using App.Core.Strategy;
using App.Core.Text;
using App.Infra.Api;
using App.Infra.Data;
using App.Infra.Display;

namespace App.Infra.Session;

public record SaveSlotInfo(
    string SaveName,
    DateTime LastModifiedLocal,
    int CharactersCount,
    int TurnsCount,
    bool IsLastSave,
    bool IsBattleActive,
    string? PlayerName,
    string? OpponentName,
    string Kind
)
{
    public string DisplayTitle => IsLastSave ? $"{SaveName} [ОСТАННІЙ СЕЙВ]" : SaveName;

    public string SummaryLine
    {
        get
        {
            var battleText = IsBattleActive && !string.IsNullOrWhiteSpace(PlayerName) && !string.IsNullOrWhiteSpace(OpponentName)
                ? $" | Бій: {PlayerName} vs {OpponentName}"
                : string.Empty;
            return $"{Kind} · Персонажів: {CharactersCount}, Кроків: {TurnsCount} · {LastModifiedLocal:yyyy-MM-dd HH:mm:ss}{battleText}";
        }
    }
}

public class RpgAppSession
{
    private static readonly HashSet<string> MutatingCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "create", "create-char", "new-char",
        "import-char", "load-char",
        "set-strategy", "strat",
        "equip", "add-item",
        "learn", "add-ability",
        "heal",
        "attack", "duel", "play", "continue", "resume",
        "start-battle", "next-turn", "act"
    };

    private static readonly HashSet<string> ExplicitSaveCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "save", "persist", "load", "restore", "delete-save", "remove-save"
    };

    private static readonly HashSet<string> LoadCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "load", "restore"
    };

    private readonly DisplayerCharacterObserver _observer;
    private bool _isDirty;

    public AppStoragePaths StoragePaths { get; }
    public IDisplayer Displayer { get; }
    public JsonRepositoryManager RepoManager { get; }
    public IPortraitCacheService PortraitCache { get; }
    public ICharacterCatalogProvider CatalogProvider { get; }
    public Game Game { get; }
    public TextDocument Document { get; }
    public App.CLI.CLI Cli { get; }
    public bool IsDirty => _isDirty;

    public RpgAppSession(
        IDisplayer displayer,
        string? customDataDir = null,
        Func<string>? inputReader = null,
        IPortraitCacheService? portraitCache = null,
        ICharacterCatalogProvider? catalogProvider = null,
        JsonRepositoryManager? repoManager = null)
    {
        Displayer = displayer ?? throw new ArgumentNullException(nameof(displayer));

        StoragePaths = !string.IsNullOrWhiteSpace(customDataDir)
            ? AppStoragePaths.FromDirectory(customDataDir)
            : AppStoragePaths.CreateDefault();
        StoragePaths.EnsureDirectoriesExist();

        RepoManager = repoManager ?? new JsonRepositoryManager(StoragePaths.RepositoryFilePath);
        PortraitCache = portraitCache ?? new LocalPortraitCacheService(StoragePaths.PortraitsCacheDirectory);
        CatalogProvider = catalogProvider ?? new CachedCatalogProvider(
            new GenshinHttpCatalogProvider(),
            StoragePaths.CatalogCacheDirectory,
            PortraitCache);

        Game = new Game(Displayer);
        Document = new TextDocument("Журнал польових досліджень", Displayer);
        var chapter = new Heading("Аналіз локації", 1, Document.Root);
        chapter.Add(new Paragraph("Автоматизоване зчитування показників довкілля та стан захисних бар'єрів."));
        Document.Root.Add(chapter);

        _observer = new DisplayerCharacterObserver(Displayer);

        InitializeGameState();

        Cli = new App.CLI.CLI(Displayer, inputReader: inputReader);
        var dialog = inputReader != null ? new CharacterDialog(inputReader, Displayer.Display) : null;

        Cli.UseStrategy(new InformationCommandStrategy(Game, Document, Displayer, CatalogProvider, PortraitCache, StoragePaths));
        Cli.UseStrategy(new TransformCommandStrategy(Game, Displayer, dialog: dialog, catalogProvider: CatalogProvider, portraitCache: PortraitCache));
        Cli.UseStrategy(new InfrastructureCommandStrategy(Game, Document, RepoManager, Displayer));
        Cli.UseStrategy(new GameCommandStrategy(Game, Displayer, reader: inputReader, writer: Displayer.Display, repository: RepoManager));

        Cli.CommandExecuted += (cmd, res) =>
        {
            if (!res.Success) return;

            if (LoadCommands.Contains(cmd))
            {
                RefreshLoadedCharacters();
            }

            if (ExplicitSaveCommands.Contains(cmd))
            {
                _isDirty = false;
            }
            else if (MutatingCommands.Contains(cmd))
            {
                _isDirty = true;
            }
        };
    }

    public static string? ParseDataDirArgument(string[] args, out List<string> remainingArgs)
    {
        string? customDataDir = null;
        remainingArgs = [];
        for (int i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "--data-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                customDataDir = args[++i];
            }
            else if (args[i].StartsWith("--data-dir=", StringComparison.OrdinalIgnoreCase))
            {
                customDataDir = args[i]["--data-dir=".Length..];
            }
            else
            {
                remainingArgs.Add(args[i]);
            }
        }
        return customDataDir;
    }

    public void MarkDirty() => _isDirty = true;

    public void RefreshLoadedCharacters()
    {
        foreach (var ch in Game.Characters)
        {
            ch.AttachObserver(_observer);
            if (string.IsNullOrWhiteSpace(ch.LocalGraphicPath))
            {
                ch.LocalGraphicPath = PortraitCache.GetCachedPortraitPath(ch.Name, "portrait");
            }
        }
    }

    public void AttachCharacterObserver(Character character)
    {
        character.AttachObserver(_observer);
    }

    public void SaveSnapshot(string saveName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(saveName);
        RepoManager.SaveFullState(saveName, Game.ExportCurrentConfig(saveName), Document.Root);
        _isDirty = false;
        Displayer.Display($"[Сховище] Стан збережено у '{saveName}' -> {RepoManager.FilePath}.");
    }

    public bool LoadSave(string? saveName = null)
    {
        var args = string.IsNullOrWhiteSpace(saveName) ? "load" : $"load \"{saveName}\"";
        var res = Cli.ExecCommand(args);
        if (res.Success)
        {
            RefreshLoadedCharacters();
            _isDirty = false;
        }
        return res.Success;
    }

    public bool DeleteSave(string saveName)
    {
        if (string.IsNullOrWhiteSpace(saveName))
            return false;
        var res = Cli.ExecCommand($"delete-save \"{saveName}\"");
        return res.Success;
    }

    public IReadOnlyList<SaveSlotInfo> GetAvailableSaves()
    {
        var repo = RepoManager.LoadRepository();
        if (repo.Saves == null || repo.Saves.Count == 0)
            return [];

        var lastSave = RepoManager.GetLastSaveName();
        var slots = new List<SaveSlotInfo>();
        var gameStateNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (repo.Saves.TryGetValue("GameStates", out var stateSaves))
        {
            foreach (var save in stateSaves.OfType<GameStateSave>().OrderByDescending(s => s.LastModified))
            {
                var name = save.SaveName ?? "Unnamed";
                gameStateNames.Add(name);
                slots.Add(new SaveSlotInfo(
                    SaveName: name,
                    LastModifiedLocal: save.LastModified.ToLocalTime(),
                    CharactersCount: save.Roster?.Characters?.Count ?? 0,
                    TurnsCount: save.Turns.Count,
                    IsLastSave: string.Equals(name, lastSave, StringComparison.OrdinalIgnoreCase),
                    IsBattleActive: save.IsTurnBasedActive,
                    PlayerName: save.PlayerName,
                    OpponentName: save.OpponentName,
                    Kind: "Стан гри"
                ));
            }
        }

        if (repo.Saves.TryGetValue("Characters", out var charSaves))
        {
            foreach (var save in charSaves.OfType<CharacterSave>().OrderByDescending(s => s.LastModified))
            {
                var name = save.SaveName ?? "Unnamed";
                if (gameStateNames.Contains(name))
                    continue;

                slots.Add(new SaveSlotInfo(
                    SaveName: name,
                    LastModifiedLocal: save.LastModified.ToLocalTime(),
                    CharactersCount: save.Characters?.Count ?? 0,
                    TurnsCount: 0,
                    IsLastSave: string.Equals(name, lastSave, StringComparison.OrdinalIgnoreCase),
                    IsBattleActive: false,
                    PlayerName: null,
                    OpponentName: null,
                    Kind: "Персонажі"
                ));
            }
        }

        return slots;
    }

    public void AutoSaveIfDirty()
    {
        if (!_isDirty) return;
        RepoManager.SaveFullState("AutoSave", Game.ExportCurrentConfig("AutoSave"), Document.Root);
        _isDirty = false;
        Displayer.Display($"[Автозбереження] Стан збережено у 'AutoSave' -> {RepoManager.FilePath}.");
    }

    private void InitializeGameState()
    {
        var lastSaveName = RepoManager.GetLastSaveName();
        var loadedConfig = RepoManager.LoadGameState(string.Empty);

        if (loadedConfig != null && loadedConfig.Characters.Count > 0)
        {
            Game.StartGame(loadedConfig);
            RefreshLoadedCharacters();

            var savedHeading = RepoManager.LoadTextHeading(lastSaveName);
            if (savedHeading != null)
            {
                Document.RestoreFrom(savedHeading);
            }

            Displayer.Display($"[Сховище] Відновлено останній сейв '{lastSaveName ?? loadedConfig.ConfigName}' із {RepoManager.FilePath} (персонажів: {Game.Characters.Count}, кроків бою: {Game.Turns.Count}).");

            if (Game.CanResumeBattle())
            {
                var (p, e) = Game.GetActiveBattleFighters();
                Displayer.Display($"[Гра] Знайдено незавершений бій: {p!.Name} (HP {p.Health:F0}/{p.MaxHealth:F0}) vs {e!.Name} (HP {e.Health:F0}/{e.MaxHealth:F0}). Введіть 'continue' або 'play' для продовження.");
            }
            return;
        }

        SeedStarterCharacters();
        Displayer.Display($"[Сховище] Нова сесія ({RepoManager.FilePath}). Ініціалізовано стартових персонажів.");
    }

    private void SeedStarterCharacters()
    {
        EnsureStarterCharacter(
            "Жрець Форайс", 120, 24, 0.15, armor: 5, speed: 110,
            "https://assets.genshin-rpg.local/avatars/priest_forais.png",
            new MagicAttackStrategy(0.10),
            [
                new Ability("Молитва зцілення", 0, DamageType.Magic, healAmount: 35, targetsSelf: true,
                    appliedEffect: new StatusEffect("Благословення світла", EffectKind.Buff, 2, flatDamageBonus: 6, healPerTurn: 8)),
                new Ability("Священне сяйво", 28, DamageType.Magic, flatBonus: 5, resistancePenetration: 0.10),
                new Ability("Кара небес", 32, DamageType.Magic, proficiencyBonus: 0.15)
            ],
            [
                new Item("Освячений посох", 15, 5, armorMod: 1, flatDamageBonus: 4, proficiencyBonus: 0.10),
                new Item("Фоліант віри", 10, 3, speedMod: 5)
            ]
        );

        EnsureStarterCharacter(
            "Вор Ярнам", 105, 32, 0.08, armor: 3, speed: 150,
            "https://assets.genshin-rpg.local/avatars/thief_yharnam.png",
            new CriticalAttackStrategy(2.0),
            [
                new Ability("Удар у спину", 40, DamageType.Physical, resistancePenetration: 0.15),
                new Ability("Ослаблюючий дротик", 18, DamageType.Physical,
                    appliedEffect: new StatusEffect("Слабкість", EffectKind.Debuff, 2, damageDebility: 0.25, speedMod: -20))
            ],
            [
                new Item("Мисливський кинджал", 5, 8, speedMod: 10, resistancePenetration: 0.05),
                new Item("Плащ тіней", 10, 2, armorMod: 2)
            ]
        );

        EnsureStarterCharacter(
            "Лучник Лордран", 115, 30, 0.10, armor: 4, speed: 200,
            "https://assets.genshin-rpg.local/avatars/archer_lordran.png",
            new CriticalAttackStrategy(1.8),
            [
                new Ability("Влучний постріл", 36, DamageType.Physical, resistancePenetration: 0.10),
                new Ability("Град стріл", 30, DamageType.Physical)
            ],
            [
                new Item("Великий лук Драконоборця", 10, 7, speedMod: 10),
                new Item("Колчан соколиного ока", 5, 4, proficiencyBonus: 0.10)
            ]
        );

        EnsureStarterCharacter(
            "Слідопит Орін", 125, 26, 0.12, armor: 4, speed: 130,
            "https://assets.genshin-rpg.local/avatars/ranger_orin.png",
            new CriticalAttackStrategy(2.0),
            [new Ability("Тіньовий крок", 32, DamageType.Physical)],
            [new Item("Магічний компас", 15, 4, speedMod: 10)]);

        EnsureStarterCharacter(
            "Вартовий Грім", 140, 22, 0.20, armor: 10, speed: 95,
            "https://assets.genshin-rpg.local/avatars/guardian_grim.png",
            new StandardAttackStrategy(),
            [
                new Ability("Щит світла", 25, DamageType.Physical,
                    appliedEffect: new StatusEffect("Укріплення", EffectKind.Buff, 2, armorMod: 6), targetsSelf: true)
            ],
            [new Item("Залізний панцир", 20, 2, armorMod: 5)]);

        EnsureStarterCharacter(
            "Печерний Троль", 180, 30, 0.08, armor: 8, speed: 85,
            "https://assets.genshin-rpg.local/avatars/cave_troll.png",
            new ArmorPiercingAttackStrategy(),
            [new Ability("Удар палицею", 35, DamageType.Physical)],
            [new Item("Важкий камінь", 10, 5)]);
    }

    private void EnsureStarterCharacter(
        string name,
        double hp,
        double power,
        double resist,
        double armor,
        double speed,
        string url,
        IAttackStrategy strategy,
        List<Ability> abilities,
        List<Item> items)
    {
        if (Game.Characters.All(c => !string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            var ch = Game.CreateCharacter(name, hp, power, resist, abilities, items, url, notifyDisplayer: false, armor: armor, speed: speed);
            ch.AttachObserver(_observer);
            ch.SetAttackStrategy(strategy);
        }
    }
}
