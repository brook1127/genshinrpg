using App.Core.Catalog;
using App.Core.Combat;
using App.Core.Mediator;
using App.Core.Persistence;
using App.Infra.Display;

namespace App.Core.Characters;

public class Game : IGameMediator
{
    private sealed class NullDisplayer : IDisplayer
    {
        public void Display(string message) { }
        public void Display(IDisplayable item) { }
        public void DisplayInline(string message) { }
    }

    private readonly IDisplayer _displayer;
    private readonly List<Turn> _turns = [];

    public List<Character> Characters { get; } = [];
    public IReadOnlyList<Turn> Turns => _turns;
    public GameConfig? CurrentConfig { get; private set; }
    public Turn? CurrentTurn => _turns.LastOrDefault();

    public Game(IDisplayer? displayer = null)
    {
        _displayer = displayer ?? new NullDisplayer();
    }

    public Character CreateCharacter(
        string name,
        double health,
        double power,
        double resistance,
        IEnumerable<Ability>? abilities = null,
        IEnumerable<Item>? items = null,
        string? graphicUrl = null,
        bool notifyDisplayer = true,
        double armor = 0,
        double speed = 100)
    {
        var newChar = new Character(name, health, power, resistance, armor, speed, graphicUrl);

        if (abilities != null)
        {
            foreach (var ability in abilities)
                newChar.AddAbility(ability);
        }

        if (items != null)
        {
            foreach (var item in items)
                newChar.AddItem(item);
        }

        RegisterCharacter(newChar);

        if (notifyDisplayer)
        {
            _displayer.Display($"New character was created: {name}");
            _displayer.Display(new CharacterDto(newChar));
        }

        return newChar;
    }

    public Character ImportCatalogCharacter(CatalogCharacterModel model, bool notifyDisplayer = true)
    {
        ArgumentNullException.ThrowIfNull(model);
        var existing = Characters.FirstOrDefault(c => string.Equals(c.Name, model.Name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
            return existing;

        var profile = model.ToCharacterProfile();
        var character = new Character(profile);
        RegisterCharacter(character);

        if (notifyDisplayer)
        {
            _displayer.Display($"Завантажено персонажа з каталогу: {character.Name} ({profile.Element})");
            _displayer.Display(new CharacterDto(character));
        }

        return character;
    }

    public IReadOnlyList<Character> LoadCharactersFromCatalog(ICharacterCatalogProvider provider, params string[] ids)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var loaded = new List<Character>();

        var targetIds = ids.Length > 0 ? ids : provider.GetAvailableIds().ToArray();
        foreach (var id in targetIds)
        {
            var model = provider.GetCharacter(id);
            if (model != null)
            {
                loaded.Add(ImportCatalogCharacter(model, notifyDisplayer: false));
            }
        }
        return loaded;
    }

    public void RegisterCharacter(Character character)
    {
        if (!Characters.Contains(character))
        {
            Characters.Add(character);
            character.Mediator = this;
        }
    }

    public void Attack(Character attacker, Character target)
    {
        var calc = attacker.CalculateStrategyAttack(target);
        _displayer.Display($"[Посередник] Бій: {attacker.Name} атакує {target.Name}. Застосовано стратегію {attacker.AttackStrategy.GetType().Name}. Шкода: {calc.FinalDamage:F1}");
        target.TakeDamage(calc.FinalDamage);
    }

    public void Broadcast(Character sender, string message)
    {
        _displayer.Display($"[Посередник] {sender.Name} транслює повідомлення: \"{message}\"");
    }

    public Character? FindCharacter(string nameOrId)
    {
        if (int.TryParse(nameOrId, out int id) && id >= 1 && id <= Characters.Count)
        {
            return Characters[id - 1];
        }

        return Characters.FirstOrDefault(c => string.Equals(c.Name, nameOrId, StringComparison.OrdinalIgnoreCase))
            ?? Characters.FirstOrDefault(c => c.Name.Contains(nameOrId, StringComparison.OrdinalIgnoreCase));
    }

    public GameConfig SetupGame(
        IEnumerable<Character>? participants = null,
        string? configName = null,
        int maxTurns = 50,
        Character? player = null,
        Character? opponent = null)
    {
        var selected = participants?.ToList() ?? Characters.ToList();
        var fullRoster = Characters.ToList();
        foreach (var participant in selected)
        {
            if (!fullRoster.Contains(participant))
                fullRoster.Add(participant);
        }

        var config = new GameConfig
        {
            ConfigName = configName ?? $"Battle-{DateTime.Now:yyyyMMdd-HHmmss}",
            Characters = fullRoster,
            ParticipantNames = selected.Select(c => c.Name).ToList(),
            PlayerName = player?.Name ?? selected.ElementAtOrDefault(0)?.Name,
            OpponentName = opponent?.Name ?? selected.ElementAtOrDefault(1)?.Name,
            CurrentTurnNumber = _turns.Count,
            MaxTurns = Math.Max(1, maxTurns),
            IsTurnBasedActive = selected.Count >= 2,
            TurnHistory = _turns.ToList()
        };

        CurrentConfig = config;
        return config;
    }

    public void StartGame(GameConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        CurrentConfig = config;

        if (config.Characters.Count > 0)
        {
            Characters.Clear();
            foreach (var c in config.Characters)
            {
                RegisterCharacter(c);
            }
        }

        _turns.Clear();
        if (config.TurnHistory.Count > 0)
        {
            _turns.AddRange(config.TurnHistory);
        }
    }

    public Turn BeginNextTurn(IEnumerable<Character>? participants = null)
    {
        if (CurrentTurn != null && !CurrentTurn.IsCompleted)
            CurrentTurn.CompleteTurn();

        var roster = participants?.ToList()
            ?? GetActiveBattleParticipants();

        var nextNumber = _turns.Count + 1;
        var turn = new Turn(nextNumber, roster);
        turn.BeginTurn();
        _turns.Add(turn);

        if (CurrentConfig != null)
        {
            CurrentConfig.CurrentTurnNumber = nextNumber;
            CurrentConfig.TurnHistory = _turns.ToList();
            CurrentConfig.IsTurnBasedActive = true;
        }

        return turn;
    }

    public TurnActionRecord ExecuteTurnAction(ActionId actionId, Character actor, Character target, int abilityIndex = 0)
    {
        var turn = CurrentTurn ?? BeginNextTurn([actor, target]);
        var record = turn.Act(actionId, actor, target, abilityIndex);

        if (CurrentConfig != null)
        {
            CurrentConfig.TurnHistory = _turns.ToList();
        }

        return record;
    }

    public IReadOnlyList<TurnActionRecord> GetBattleHistory()
    {
        return _turns.SelectMany(t => t.History).ToList();
    }

    public void ClearTurns()
    {
        _turns.Clear();
        if (CurrentConfig != null)
        {
            CurrentConfig.CurrentTurnNumber = 0;
            CurrentConfig.TurnHistory.Clear();
            CurrentConfig.IsTurnBasedActive = false;
        }
    }

    public GameConfig ExportCurrentConfig(string? configName = null)
    {
        var config = CurrentConfig ?? new GameConfig();
        if (!string.IsNullOrWhiteSpace(configName))
            config.ConfigName = configName;
        config.Characters = Characters.ToList();
        config.CurrentTurnNumber = _turns.Count;
        config.TurnHistory = _turns.ToList();
        config.LastSavedAt = DateTime.UtcNow;
        if (config.ParticipantNames.Count == 0 && Characters.Count >= 2)
            config.ParticipantNames = Characters.Take(2).Select(c => c.Name).ToList();
        CurrentConfig = config;
        return config;
    }

    public void SaveGameState(IGameStateRepository repository, string saveName)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var config = ExportCurrentConfig(saveName);
        repository.SaveGameState(saveName, config);
    }

    public bool LoadGameState(IGameStateRepository repository, string saveName)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var loaded = repository.LoadGameState(saveName);
        if (loaded == null)
            return false;

        StartGame(loaded);
        return true;
    }

    public (Character? Player, Character? Opponent) GetActiveBattleFighters()
    {
        if (CurrentConfig == null)
            return (null, null);

        var player = !string.IsNullOrWhiteSpace(CurrentConfig.PlayerName)
            ? FindCharacterByExactOrFallback(CurrentConfig.PlayerName)
            : null;
        var opponent = !string.IsNullOrWhiteSpace(CurrentConfig.OpponentName)
            ? FindCharacterByExactOrFallback(CurrentConfig.OpponentName)
            : null;

        if (player == null && CurrentConfig.ParticipantNames.Count >= 1)
            player = FindCharacterByExactOrFallback(CurrentConfig.ParticipantNames[0]);
        if (opponent == null && CurrentConfig.ParticipantNames.Count >= 2)
            opponent = FindCharacterByExactOrFallback(CurrentConfig.ParticipantNames[1]);

        if (player != null && opponent != null && player != opponent)
            return (player, opponent);

        return (null, null);
    }

    public bool CanResumeBattle()
    {
        if (CurrentConfig == null || !CurrentConfig.IsTurnBasedActive)
            return false;

        var (player, opponent) = GetActiveBattleFighters();
        return player != null && opponent != null && player.IsAlive && opponent.IsAlive;
    }

    public void MarkBattleFinished()
    {
        if (CurrentConfig != null)
            CurrentConfig.IsTurnBasedActive = false;
    }

    private Character? FindCharacterByExactOrFallback(string name)
    {
        return Characters.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    private List<Character> GetActiveBattleParticipants()
    {
        if (CurrentConfig != null && CurrentConfig.ParticipantNames.Count >= 2)
        {
            var matched = CurrentConfig.ParticipantNames
                .Select(n => Characters.FirstOrDefault(c => string.Equals(c.Name, n, StringComparison.OrdinalIgnoreCase)))
                .Where(c => c != null)
                .Cast<Character>()
                .ToList();

            if (matched.Count >= 2)
                return matched;
        }

        return Characters.Where(c => c.IsAlive).ToList();
    }
}
