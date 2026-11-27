using App.Core.Characters;

namespace App.Core.Combat;

public class Turn
{
    private const double ActionPointThreshold = 100.0;

    private readonly List<Character> _participants;
    private readonly List<Character> _actionQueue = [];
    private readonly List<TurnActionRecord> _history = [];
    private readonly List<string> _statusMessages = [];

    public int TurnNumber { get; }
    public IReadOnlyList<Character> Participants => _participants;
    public IReadOnlyList<Character> ActionQueue => _actionQueue;
    public IReadOnlyList<TurnActionRecord> History => _history;
    public IReadOnlyList<string> StatusMessages => _statusMessages;
    public bool IsCompleted { get; private set; }
    public bool HasBegun { get; private set; }

    public Turn(int turnNumber, IEnumerable<Character> participants)
    {
        TurnNumber = Math.Max(1, turnNumber);
        _participants = participants?.Where(p => p != null).ToList() ?? [];
    }

    public static Turn FromSavedState(
        int turnNumber,
        IEnumerable<Character> participants,
        IEnumerable<TurnActionRecord> history,
        bool isCompleted,
        IEnumerable<string>? statusMessages = null,
        IEnumerable<Character>? actionQueue = null)
    {
        var turn = new Turn(turnNumber, participants)
        {
            IsCompleted = isCompleted,
            HasBegun = true
        };
        turn._history.AddRange(history);
        if (statusMessages != null)
            turn._statusMessages.AddRange(statusMessages);
        if (actionQueue != null)
            turn._actionQueue.AddRange(actionQueue.Where(c => c != null));
        return turn;
    }

    public IReadOnlyList<Character> BeginTurn()
    {
        _actionQueue.Clear();
        _statusMessages.Clear();
        HasBegun = true;

        var alive = _participants.Where(p => p.IsAlive).ToList();
        if (alive.Count == 0)
        {
            IsCompleted = true;
            return _actionQueue;
        }

        foreach (var ch in alive)
        {
            var tickLogs = ch.TickEffects();
            _statusMessages.AddRange(tickLogs);
        }

        alive = _participants.Where(p => p.IsAlive).ToList();
        if (alive.Count == 0)
        {
            IsCompleted = true;
            return _actionQueue;
        }

        foreach (var ch in alive)
        {
            ch.AddActionPoints(ch.Speed);
        }

        while (alive.All(c => c.ActionPoints < ActionPointThreshold))
        {
            foreach (var ch in alive)
                ch.AddActionPoints(ch.Speed);
        }

        var simAp = alive.ToDictionary(c => c, c => c.ActionPoints);
        var assigned = alive.ToDictionary(c => c, _ => 0);

        const int maxSafetyActions = 32;
        while (_actionQueue.Count < maxSafetyActions)
        {
            var ready = alive
                .Where(c => simAp[c] >= ActionPointThreshold)
                .OrderByDescending(c => simAp[c])
                .ThenBy(c => assigned[c])
                .ThenByDescending(c => c.Speed)
                .FirstOrDefault();

            if (ready == null)
                break;

            _actionQueue.Add(ready);
            simAp[ready] -= ActionPointThreshold;
            assigned[ready]++;
        }

        return _actionQueue;
    }

    public TurnActionRecord Act(ActionId actionId, Character actor, Character target, int abilityIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArgumentNullException.ThrowIfNull(target);

        var result = actor.Action(actionId, target, abilityIndex);
        if (actor.ActionPoints >= ActionPointThreshold)
            actor.ConsumeActionPoints(ActionPointThreshold);

        var record = new TurnActionRecord(
            TurnNumber: TurnNumber,
            StepIndex: _history.Count + 1,
            ActorName: actor.Name,
            TargetName: (actionId == ActionId.UseAbility && abilityIndex >= 0 && abilityIndex < actor.Abilities.Count && actor.Abilities[abilityIndex].TargetsSelf)
                ? actor.Name
                : target.Name,
            ActionId: result.ActionId,
            ActionName: result.ActionName,
            AbilityName: result.AbilityName,
            DamageDealt: result.DamageDealt,
            HealAmount: result.HealAmount,
            EffectApplied: result.EffectApplied,
            TargetHealthBefore: result.TargetHealthBefore,
            TargetHealthAfter: result.TargetHealthAfter,
            Breakdown: result.Breakdown,
            Timestamp: DateTime.UtcNow
        );

        _history.Add(record);
        return record;
    }

    public void CompleteTurn()
    {
        IsCompleted = true;
    }
}
