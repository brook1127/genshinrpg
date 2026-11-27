using System.Text.Encodings.Web;
using System.Text.Json;
using App.Core.Characters;
using App.Core.Combat;
using App.Core.Persistence;
using App.Core.Strategy;
using App.Core.Text;

namespace App.Infra.Data;

public class JsonRepositoryManager : IGameStateRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string FilePath => _filePath;

    public JsonRepositoryManager()
        : this(AppStoragePaths.CreateDefault().RepositoryFilePath)
    {
    }

    public JsonRepositoryManager(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = Path.GetFullPath(filePath);
    }

    public Repository LoadRepository()
    {
        if (!File.Exists(_filePath))
            return new Repository();

        var json = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(json))
            return new Repository();

        return JsonSerializer.Deserialize<Repository>(json, _options) ?? new Repository();
    }

    public void SaveRepository(Repository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        repository.LastModified = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(repository, _options);
        File.WriteAllText(_filePath, json);
    }

    public CharacterSave MapToCharacterSave(string saveName, IEnumerable<Character> characters)
    {
        var save = new CharacterSave { SaveName = saveName };
        int idCounter = 1;

        foreach (var c in characters)
        {
            var charId = idCounter++;
            var effects = c.ActiveEffects.Select(MapEffectToData).ToList();

            save.Characters!.Add(new CharacterData(
                charId,
                c.Name,
                c.Health,
                c.Power,
                c.Resistance,
                c.GraphicUrl,
                MaxHp: c.MaxHealth,
                Armor: c.BaseArmor,
                Speed: c.BaseSpeed,
                ActionPoints: c.ActionPoints,
                StrategyName: c.AttackStrategy.GetType().Name,
                Element: c.Profile.Element,
                Title: c.Profile.Title,
                ActiveEffects: effects,
                IsDefending: c.IsDefending,
                LocalGraphicPath: c.LocalGraphicPath,
                StrategyParam: GetStrategyParam(c.AttackStrategy)
            ));

            foreach (var a in c.Abilities)
            {
                save.Abilities!.Add(new AbilityData(
                    charId,
                    a.Name,
                    a.Power,
                    DamageType: a.DamageType.ToString(),
                    FlatBonus: a.FlatBonus,
                    ProficiencyBonus: a.ProficiencyBonus,
                    ResistancePenetration: a.ResistancePenetration,
                    HealAmount: a.HealAmount,
                    TargetsSelf: a.TargetsSelf,
                    Description: a.Description,
                    AppliedEffect: a.AppliedEffect != null ? MapEffectToData(a.AppliedEffect) : null
                ));
            }

            foreach (var item in c.Items)
            {
                save.Items!.Add(new ItemData(
                    charId,
                    item.Name,
                    item.HpMod,
                    item.PowerMod,
                    ArmorMod: item.ArmorMod,
                    SpeedMod: item.SpeedMod,
                    FlatDamageBonus: item.FlatDamageBonus,
                    ProficiencyBonus: item.ProficiencyBonus,
                    ResistancePenetration: item.ResistancePenetration,
                    ResistanceMod: item.ResistanceMod
                ));
            }
        }
        return save;
    }

    public List<Character> RestoreCharactersFromSave(CharacterSave save)
    {
        var restored = new List<Character>();
        if (save.Characters == null)
            return restored;

        foreach (var cData in save.Characters)
        {
            var abilities = save.Abilities?
                .Where(a => a.Id == cData.Id)
                .Select(MapDataToAbility)
                .ToList() ?? [];

            var items = save.Items?
                .Where(i => i.Id == cData.Id)
                .Select(MapDataToItem)
                .ToList() ?? [];

            var itemHpSum = items.Sum(i => i.HpMod);
            var itemPowSum = items.Sum(i => i.PowerMod);

            var maxHp = cData.MaxHp > 0 ? cData.MaxHp : Math.Max(cData.Hp, 1);
            var ch = new Character(
                cData.Name,
                Math.Max(1, maxHp - itemHpSum),
                Math.Max(0, cData.Power - itemPowSum),
                cData.Resistance,
                cData.Armor,
                cData.Speed > 0 ? cData.Speed : 100,
                cData.GraphicUrl);

            ch.Profile.Element = cData.Element ?? "Neutral";
            ch.Profile.Title = cData.Title ?? string.Empty;
            ch.LocalGraphicPath = cData.LocalGraphicPath;

            foreach (var ability in abilities)
                ch.AddAbility(ability);

            foreach (var item in items)
                ch.AddItem(item);

            ch.SetExactState(
                health: cData.Hp,
                maxHealth: maxHp,
                power: cData.Power,
                armor: cData.Armor,
                speed: cData.Speed > 0 ? cData.Speed : 100,
                actionPoints: cData.ActionPoints);

            ch.IsDefending = cData.IsDefending;

            if (!string.IsNullOrWhiteSpace(cData.StrategyName))
            {
                ch.SetAttackStrategy(ResolveStrategy(cData.StrategyName, cData.StrategyParam));
            }

            if (cData.ActiveEffects != null)
            {
                foreach (var effData in cData.ActiveEffects)
                    ch.ApplyEffect(MapDataToEffect(effData));
            }

            restored.Add(ch);
        }

        return restored;
    }

    public GameStateSave MapToGameStateSave(string saveName, GameConfig config)
    {
        return new GameStateSave
        {
            SaveName = saveName,
            ConfigName = config.ConfigName,
            PlayerName = config.PlayerName,
            OpponentName = config.OpponentName,
            ParticipantNames = config.ParticipantNames.ToList(),
            CurrentTurnNumber = config.CurrentTurnNumber,
            MaxTurns = config.MaxTurns,
            IsTurnBasedActive = config.IsTurnBasedActive,
            DifficultyMultiplier = config.DifficultyMultiplier,
            Roster = MapToCharacterSave(saveName, config.Characters),
            Turns = config.TurnHistory.Select(t => new TurnData(
                t.TurnNumber,
                t.Participants.Select(p => p.Name).ToList(),
                t.History.Select(h => new TurnActionRecordData(
                    h.TurnNumber,
                    h.StepIndex,
                    h.ActorName,
                    h.TargetName,
                    (int)h.ActionId,
                    h.ActionName,
                    h.AbilityName,
                    h.DamageDealt,
                    h.HealAmount,
                    h.EffectApplied,
                    h.TargetHealthBefore,
                    h.TargetHealthAfter,
                    h.Breakdown,
                    h.Timestamp
                )).ToList(),
                t.IsCompleted,
                t.StatusMessages.ToList(),
                t.ActionQueue.Select(a => a.Name).ToList()
            )).ToList()
        };
    }

    public GameConfig RestoreGameConfig(GameStateSave save)
    {
        var characters = save.Roster != null ? RestoreCharactersFromSave(save.Roster) : [];
        var turns = new List<Turn>();

        foreach (var tData in save.Turns)
        {
            var participants = tData.ParticipantNames
                .Select(n => characters.FirstOrDefault(c => string.Equals(c.Name, n, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Character>()
                .ToList();

            var actionQueue = (tData.ActionQueueNames ?? [])
                .Select(n => characters.FirstOrDefault(c => string.Equals(c.Name, n, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Character>()
                .ToList();

            var records = tData.History.Select(h => new TurnActionRecord(
                h.TurnNumber,
                h.StepIndex,
                h.ActorName,
                h.TargetName,
                Enum.IsDefined(typeof(ActionId), h.ActionId) ? (ActionId)h.ActionId : ActionId.Attack,
                h.ActionName,
                h.AbilityName,
                h.DamageDealt,
                h.HealAmount,
                h.EffectApplied,
                h.TargetHealthBefore,
                h.TargetHealthAfter,
                h.Breakdown,
                h.Timestamp
            )).ToList();

            turns.Add(Turn.FromSavedState(
                tData.TurnNumber,
                participants,
                records,
                tData.IsCompleted,
                tData.StatusMessages,
                actionQueue.Count > 0 ? actionQueue : null));
        }

        return new GameConfig
        {
            ConfigName = save.ConfigName,
            Characters = characters,
            ParticipantNames = save.ParticipantNames.ToList(),
            PlayerName = save.PlayerName,
            OpponentName = save.OpponentName,
            CurrentTurnNumber = save.CurrentTurnNumber,
            MaxTurns = save.MaxTurns,
            IsTurnBasedActive = save.IsTurnBasedActive,
            DifficultyMultiplier = save.DifficultyMultiplier,
            TurnHistory = turns,
            LastSavedAt = save.LastModified
        };
    }

    public void SaveGameState(string saveName, GameConfig config)
    {
        SaveFullState(saveName, config, textRoot: null);
    }

    public void SaveFullState(string saveName, GameConfig config, Heading? textRoot = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(saveName);
        ArgumentNullException.ThrowIfNull(config);

        var repo = LoadRepository();
        repo.Saves ??= new Dictionary<string, List<SaveBase>>();

        if (!repo.Saves.ContainsKey("Characters"))
            repo.Saves["Characters"] = [];
        if (!repo.Saves.ContainsKey("GameStates"))
            repo.Saves["GameStates"] = [];

        var charSave = MapToCharacterSave(saveName, config.Characters);
        var stateSave = MapToGameStateSave(saveName, config);

        repo.Saves["Characters"].RemoveAll(s => string.Equals(s.SaveName, saveName, StringComparison.OrdinalIgnoreCase));
        repo.Saves["Characters"].Add(charSave);

        repo.Saves["GameStates"].RemoveAll(s => string.Equals(s.SaveName, saveName, StringComparison.OrdinalIgnoreCase));
        repo.Saves["GameStates"].Add(stateSave);

        if (textRoot != null)
        {
            if (!repo.Saves.ContainsKey("Documents"))
                repo.Saves["Documents"] = [];

            var textSave = MapToTextSave(saveName, textRoot);
            repo.Saves["Documents"].RemoveAll(s => string.Equals(s.SaveName, saveName, StringComparison.OrdinalIgnoreCase));
            repo.Saves["Documents"].Add(textSave);
        }

        repo.LastSaveName = saveName;
        SaveRepository(repo);
    }

    public GameConfig? LoadGameState(string saveName)
    {
        var repo = LoadRepository();
        if (repo.Saves == null)
            return null;

        var targetName = string.IsNullOrWhiteSpace(saveName) ? repo.LastSaveName : saveName;

        if (repo.Saves.TryGetValue("GameStates", out var stateSaves) && stateSaves.Count > 0)
        {
            var states = stateSaves.OfType<GameStateSave>().ToList();
            GameStateSave? matchedState = !string.IsNullOrWhiteSpace(targetName)
                ? states.LastOrDefault(s => string.Equals(s.SaveName, targetName, StringComparison.OrdinalIgnoreCase))
                : null;

            matchedState ??= string.IsNullOrWhiteSpace(saveName)
                ? states.OrderByDescending(s => s.LastModified).FirstOrDefault() ?? states.LastOrDefault()
                : null;

            if (matchedState != null)
                return RestoreGameConfig(matchedState);
        }

        if (repo.Saves.TryGetValue("Characters", out var charSaves) && charSaves.Count > 0)
        {
            var chars = charSaves.OfType<CharacterSave>().ToList();
            CharacterSave? matchedChar = !string.IsNullOrWhiteSpace(targetName)
                ? chars.LastOrDefault(s => string.Equals(s.SaveName, targetName, StringComparison.OrdinalIgnoreCase))
                : null;

            matchedChar ??= string.IsNullOrWhiteSpace(saveName)
                ? chars.OrderByDescending(s => s.LastModified).FirstOrDefault() ?? chars.LastOrDefault()
                : null;

            if (matchedChar != null)
            {
                return new GameConfig
                {
                    ConfigName = matchedChar.SaveName ?? "Restored",
                    Characters = RestoreCharactersFromSave(matchedChar)
                };
            }
        }

        return null;
    }

    public Heading? LoadTextHeading(string? saveName = null)
    {
        var repo = LoadRepository();
        if (repo.Saves == null || !repo.Saves.TryGetValue("Documents", out var docSaves) || docSaves.Count == 0)
            return null;

        var targetName = string.IsNullOrWhiteSpace(saveName) ? repo.LastSaveName : saveName;
        var docs = docSaves.OfType<TextSave>().ToList();

        TextSave? matched = !string.IsNullOrWhiteSpace(targetName)
            ? docs.LastOrDefault(s => string.Equals(s.SaveName, targetName, StringComparison.OrdinalIgnoreCase))
            : null;

        matched ??= string.IsNullOrWhiteSpace(saveName)
            ? docs.OrderByDescending(s => s.LastModified).FirstOrDefault() ?? docs.LastOrDefault()
            : null;

        return matched?.TextRoot != null ? RestoreHeading(matched.TextRoot, null) : null;
    }

    public string? GetLastSaveName()
    {
        var repo = LoadRepository();
        if (!string.IsNullOrWhiteSpace(repo.LastSaveName))
            return repo.LastSaveName;

        if (repo.Saves != null && repo.Saves.TryGetValue("GameStates", out var states) && states.Count > 0)
        {
            return states.OfType<GameStateSave>()
                .OrderByDescending(s => s.LastModified)
                .FirstOrDefault()?.SaveName;
        }

        return null;
    }

    public void SetLastSaveName(string saveName)
    {
        if (string.IsNullOrWhiteSpace(saveName))
            return;

        var repo = LoadRepository();
        repo.LastSaveName = saveName;
        SaveRepository(repo);
    }

    public bool DeleteSave(string saveName)
    {
        if (string.IsNullOrWhiteSpace(saveName))
            return false;

        var repo = LoadRepository();
        if (repo.Saves == null)
            return false;

        int removed = 0;
        foreach (var list in repo.Saves.Values)
        {
            removed += list.RemoveAll(s => string.Equals(s.SaveName, saveName, StringComparison.OrdinalIgnoreCase));
        }

        if (removed == 0)
            return false;

        if (string.Equals(repo.LastSaveName, saveName, StringComparison.OrdinalIgnoreCase))
        {
            repo.LastSaveName = repo.Saves.TryGetValue("GameStates", out var states)
                ? states.OfType<GameStateSave>().OrderByDescending(s => s.LastModified).FirstOrDefault()?.SaveName
                : null;
        }

        SaveRepository(repo);
        return true;
    }

    public IReadOnlyList<string> ListSaveNames()
    {
        var repo = LoadRepository();
        if (repo.Saves == null) return [];

        var names = new List<string>();
        if (repo.Saves.TryGetValue("GameStates", out var states))
            names.AddRange(states.Select(s => s.SaveName).Where(n => !string.IsNullOrWhiteSpace(n))!);
        if (repo.Saves.TryGetValue("Characters", out var chars))
            names.AddRange(chars.Select(s => s.SaveName).Where(n => !string.IsNullOrWhiteSpace(n))!);

        return names.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public TextSave MapToTextSave(string saveName, Heading root)
    {
        return new TextSave
        {
            SaveName = saveName,
            TextRoot = ConvertHeading(root)
        };
    }

    private HeadingData ConvertHeading(Heading h)
    {
        var children = new List<object>();
        foreach (var child in h.Children)
        {
            if (child is Heading subHeading)
                children.Add(ConvertHeading(subHeading));
            else if (child is Paragraph p)
                children.Add(new ParagraphData(p.Content));
        }
        return new HeadingData(h.Name, h.Rank, children);
    }

    private Heading RestoreHeading(HeadingData data, Container? parent)
    {
        var heading = new Heading(data.Name, data.Rank, parent);
        foreach (var child in data.Children)
        {
            switch (child)
            {
                case HeadingData sub:
                    heading.Add(RestoreHeading(sub, heading));
                    break;
                case ParagraphData p:
                    heading.Add(new Paragraph(p.Content));
                    break;
                case JsonElement el when el.ValueKind == JsonValueKind.Object:
                    if (el.TryGetProperty("Content", out var contentProp) || el.TryGetProperty("content", out contentProp))
                    {
                        heading.Add(new Paragraph(contentProp.GetString() ?? string.Empty));
                    }
                    else
                    {
                        var subData = el.Deserialize<HeadingData>(_options);
                        if (subData != null)
                            heading.Add(RestoreHeading(subData, heading));
                    }
                    break;
            }
        }
        return heading;
    }

    private static StatusEffectData MapEffectToData(StatusEffect e) => new(
        e.Name,
        (int)e.Kind,
        e.DurationTurns,
        e.RemainingTurns,
        e.FlatDamageBonus,
        e.ProficiencyBonus,
        e.DamageDebility,
        e.ArmorMod,
        e.ResistanceMod,
        e.SpeedMod,
        e.DamagePerTurn,
        e.HealPerTurn);

    private static StatusEffect MapDataToEffect(StatusEffectData d) => new(
        d.Name,
        Enum.IsDefined(typeof(EffectKind), d.Kind) ? (EffectKind)d.Kind : EffectKind.Buff,
        d.DurationTurns,
        d.FlatDamageBonus,
        d.ProficiencyBonus,
        d.DamageDebility,
        d.ArmorMod,
        d.ResistanceMod,
        d.SpeedMod,
        d.DamagePerTurn,
        d.HealPerTurn)
    {
        RemainingTurns = d.RemainingTurns
    };

    private static Ability MapDataToAbility(AbilityData a)
    {
        var dmgType = Enum.TryParse<DamageType>(a.DamageType, true, out var dt) ? dt : DamageType.Physical;
        return new Ability(
            a.Name,
            a.Power,
            dmgType,
            a.FlatBonus,
            a.ProficiencyBonus,
            a.ResistancePenetration,
            a.HealAmount,
            a.AppliedEffect != null ? MapDataToEffect(a.AppliedEffect) : null,
            a.TargetsSelf,
            a.Description);
    }

    private static Item MapDataToItem(ItemData i) => new(
        i.Name,
        i.HpMod,
        i.PowerMod,
        i.ArmorMod,
        i.SpeedMod,
        i.FlatDamageBonus,
        i.ProficiencyBonus,
        i.ResistancePenetration,
        i.ResistanceMod);

    private static double? GetStrategyParam(IAttackStrategy strategy) => strategy switch
    {
        CriticalAttackStrategy c => c.Multiplier,
        MagicAttackStrategy m => m.ResistancePenetration,
        _ => null
    };

    private static IAttackStrategy ResolveStrategy(string strategyName, double? strategyParam = null) => strategyName switch
    {
        nameof(CriticalAttackStrategy) => new CriticalAttackStrategy(strategyParam ?? 2.0),
        nameof(ArmorPiercingAttackStrategy) => new ArmorPiercingAttackStrategy(),
        nameof(MagicAttackStrategy) => new MagicAttackStrategy(strategyParam ?? 0.0),
        _ => new StandardAttackStrategy()
    };
}
