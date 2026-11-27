using App.CLI.Rendering;
using App.Core.Combat;
using App.Core.Mediator;
using App.Core.Memento;
using App.Core.Observer;
using App.Core.Strategy;

namespace App.Core.Characters;

public class Character : IRenderable<Character>
{
    private readonly List<ICharacterObserver> _observers = [];
    private readonly List<StatusEffect> _activeEffects = [];

    public CharacterProfile Profile { get; }

    public string Name { get; }
    public double Health { get; private set; }
    public double MaxHealth { get; private set; }
    public double Power { get; private set; }
    public double Resistance { get; }
    public double BaseArmor { get; private set; }
    public double BaseSpeed { get; private set; }
    public double ActionPoints { get; private set; }
    public bool IsDefending { get; set; }
    public bool IsAlive => Health > 0;

    public string GraphicUrl
    {
        get => Profile.GraphicUrl;
        set => Profile.GraphicUrl = value;
    }

    public string? LocalGraphicPath
    {
        get => Profile.LocalGraphicPath;
        set => Profile.LocalGraphicPath = value;
    }

    public List<Ability> Abilities => Profile.Abilities;
    public List<Item> Items => Profile.Items;
    public IReadOnlyList<StatusEffect> ActiveEffects => _activeEffects;

    public double Armor => Math.Max(0.0, BaseArmor + Profile.TotalArmorBonus + _activeEffects.Sum(e => e.ArmorMod) + (IsDefending ? 5.0 : 0.0));
    public double Speed => Math.Max(10.0, BaseSpeed + Profile.TotalSpeedBonus + _activeEffects.Sum(e => e.SpeedMod));
    public double EffectiveResistance => Math.Clamp(
        Resistance + Profile.TotalResistanceBonus + _activeEffects.Sum(e => e.ResistanceMod) + (IsDefending ? 0.25 : 0.0),
        0.0,
        0.95);

    public IAttackStrategy AttackStrategy { get; set; } = new StandardAttackStrategy();

    public IGameMediator? Mediator { get; set; }

    public IReadOnlyList<ICharacterObserver> Observers => _observers;

    public Character(
        string name,
        double health,
        double power,
        double resistance = 0,
        string? graphicUrl = null)
        : this(name, health, power, resistance, armor: 0, speed: 100, graphicUrl: graphicUrl)
    {
    }

    public Character(
        string name,
        double health,
        double power,
        double resistance,
        double armor,
        double speed,
        string? graphicUrl = null)
    {
        Name = name;
        Health = health;
        MaxHealth = Math.Max(health, 1);
        Power = power;
        Resistance = resistance;
        BaseArmor = Math.Max(0, armor);
        BaseSpeed = Math.Max(10, speed);
        Profile = new CharacterProfile(name, health, power, armor, resistance, speed, graphicUrl);
    }

    public Character(CharacterProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        Profile = profile;
        Name = profile.Name;
        BaseArmor = profile.BaseArmor;
        BaseSpeed = profile.BaseSpeed;
        Resistance = profile.BaseResistance;
        Health = profile.BaseHealth + profile.TotalHpBonus;
        MaxHealth = Math.Max(Health, 1);
        Power = profile.BaseDamage + profile.TotalPowerBonus;
    }

    public void SetAttackStrategy(IAttackStrategy strategy)
    {
        AttackStrategy = strategy ?? new StandardAttackStrategy();
    }

    public void AddAbility(Ability ability)
    {
        Profile.AddAbility(ability);

        foreach (var observer in _observers.ToList())
        {
            observer.OnAbilityAdded(this, ability);
        }
    }

    public void AddItem(Item item)
    {
        var oldHealth = Health;
        Profile.AddItem(item);
        Health += item.HpMod;
        MaxHealth += Math.Max(0, item.HpMod);
        Power += item.PowerMod;

        foreach (var observer in _observers.ToList())
        {
            observer.OnItemAdded(this, item);
            if (Math.Abs(oldHealth - Health) > 0.001)
            {
                observer.OnHealthChanged(this, oldHealth, Health);
            }
        }
    }

    public void Heal(double amount)
    {
        if (amount <= 0) return;
        var oldHealth = Health;
        Health = Math.Min(MaxHealth, Health + amount);

        foreach (var observer in _observers.ToList())
        {
            if (Math.Abs(oldHealth - Health) > 0.001)
            {
                observer.OnHealthChanged(this, oldHealth, Health);
            }
        }
    }

    public void Heal(Character target, double amount = 30)
    {
        ArgumentNullException.ThrowIfNull(target);
        target.Heal(amount);
    }

    public void TakeDamage(double damage)
    {
        if (damage < 0) damage = 0;

        var oldHealth = Health;
        Health = Math.Max(0, Health - damage);

        foreach (var observer in _observers.ToList())
        {
            observer.OnDamageTaken(this, damage, Health);
            observer.OnHealthChanged(this, oldHealth, Health);

            if (Health <= 0)
            {
                observer.OnDied(this);
            }
        }
    }

    public void Attack(Character target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (Mediator != null)
        {
            Mediator.Attack(this, target);
            return;
        }

        var result = CalculateStrategyAttack(target);
        target.TakeDamage(result.FinalDamage);
    }

    public DamageCalculationResult CalculateStrategyAttack(Character target)
    {
        if (AttackStrategy is ArmorPiercingAttackStrategy)
            return DamageCalculator.CalculateTrue(this, target);

        if (AttackStrategy is MagicAttackStrategy magicStrat)
            return DamageCalculator.CalculateMagic(this, target, extraResistancePenetration: magicStrat.ResistancePenetration);

        var mult = AttackStrategy is CriticalAttackStrategy crit ? crit.Multiplier : 1.0;
        return DamageCalculator.CalculatePhysical(this, target, strategyMultiplier: mult);
    }

    public ActionExecutionResult Action(int actionId, Character target, int abilityIndex = 0)
    {
        var parsed = Enum.IsDefined(typeof(ActionId), actionId)
            ? (ActionId)actionId
            : ActionId.Attack;
        return Action(parsed, target, abilityIndex);
    }

    public ActionExecutionResult Action(ActionId actionId, Character target, int abilityIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(target);

        switch (actionId)
        {
            case ActionId.Attack:
            {
                var hpBefore = target.Health;
                var calc = CalculateStrategyAttack(target);
                if (Mediator != null)
                    Mediator.Attack(this, target);
                else
                    target.TakeDamage(calc.FinalDamage);

                return new ActionExecutionResult(
                    ActionId.Attack,
                    "Атака",
                    null,
                    calc.FinalDamage,
                    0,
                    null,
                    hpBefore,
                    target.Health,
                    calc.Breakdown
                );
            }

            case ActionId.MagicAttack:
            {
                var hpBefore = target.Health;
                var extraPen = AttackStrategy is MagicAttackStrategy m ? m.ResistancePenetration : 0.0;
                var calc = DamageCalculator.CalculateMagic(this, target, extraResistancePenetration: extraPen);
                target.TakeDamage(calc.FinalDamage);

                return new ActionExecutionResult(
                    ActionId.MagicAttack,
                    "Магічна атака",
                    null,
                    calc.FinalDamage,
                    0,
                    null,
                    hpBefore,
                    target.Health,
                    calc.Breakdown
                );
            }

            case ActionId.UseAbility:
            {
                var ability = Abilities.Count > 0
                    ? Abilities[Math.Clamp(abilityIndex, 0, Abilities.Count - 1)]
                    : new Ability("Сильний удар", Power * 1.3, DamageType.Physical);

                var actualTarget = ability.TargetsSelf ? this : target;
                var hpBefore = actualTarget.Health;
                double dmgDealt = 0;
                double healDone = 0;
                string? appliedEffect = null;
                var breakdown = string.Empty;

                if (ability.HealAmount > 0)
                {
                    var beforeSelf = actualTarget.Health;
                    Heal(actualTarget, ability.HealAmount);
                    healDone = actualTarget.Health - beforeSelf;
                    breakdown = $"Зцілення '{ability.Name}': +{healDone:F1} HP";
                }
                else if (ability.Power > 0 && !ability.TargetsSelf)
                {
                    var calc = DamageCalculator.Calculate(ability.DamageType, this, actualTarget, ability);
                    dmgDealt = calc.FinalDamage;
                    actualTarget.TakeDamage(dmgDealt);
                    breakdown = calc.Breakdown;
                }

                if (ability.AppliedEffect != null)
                {
                    var effectClone = ability.AppliedEffect.Clone();
                    var effectTarget = effectClone.Kind == EffectKind.Buff ? this : target;
                    effectTarget.ApplyEffect(effectClone);
                    appliedEffect = $"{effectClone.Name} ({effectClone.Kind}, {effectClone.DurationTurns} х.) -> {effectTarget.Name}";
                    breakdown = string.IsNullOrEmpty(breakdown) ? appliedEffect : $"{breakdown}; Ефект: {appliedEffect}";
                }

                return new ActionExecutionResult(
                    ActionId.UseAbility,
                    $"Здібність: {ability.Name}",
                    ability.Name,
                    dmgDealt,
                    healDone,
                    appliedEffect,
                    hpBefore,
                    actualTarget.Health,
                    breakdown
                );
            }

            case ActionId.Defend:
            {
                IsDefending = true;
                return new ActionExecutionResult(
                    ActionId.Defend,
                    "Захист",
                    null,
                    0,
                    0,
                    "Захисна стійка (+5 броні, +25% опору на хід)",
                    Health,
                    Health,
                    $"{Name} перейшов у захисну стійку (+5 броні, +25% опору)."
                );
            }

            case ActionId.Heal:
            {
                var hpBefore = target.Health;
                Heal(target, 30);
                var healed = target.Health - hpBefore;
                return new ActionExecutionResult(
                    ActionId.Heal,
                    "Лікування",
                    null,
                    0,
                    healed,
                    null,
                    hpBefore,
                    target.Health,
                    $"{Name} зцілив {target.Name} на {healed:F1} HP."
                );
            }

            default:
                return new ActionExecutionResult(
                    actionId,
                    "Пропуск",
                    null,
                    0,
                    0,
                    null,
                    target.Health,
                    target.Health,
                    $"{Name} пропускає дію."
                );
        }
    }

    public CharacterStatusReport CheckStatus() => new(
        Name,
        IsAlive,
        Health,
        MaxHealth,
        Power,
        Armor,
        EffectiveResistance,
        Speed,
        ActionPoints,
        IsDefending,
        AttackStrategy.StrategyName,
        _activeEffects.Select(e => e.Clone()).ToList()
    );

    public void ApplyEffect(StatusEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        var existing = _activeEffects.FirstOrDefault(e => string.Equals(e.Name, effect.Name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            _activeEffects.Remove(existing);
        }
        _activeEffects.Add(effect.Clone());
    }

    public IReadOnlyList<string> TickEffects()
    {
        var messages = new List<string>();
        IsDefending = false;

        foreach (var effect in _activeEffects.ToList())
        {
            if (effect.DamagePerTurn > 0 && IsAlive)
            {
                TakeDamage(effect.DamagePerTurn);
                messages.Add($"[Ефект] {Name} отримує {effect.DamagePerTurn:F1} шкоди від '{effect.Name}' (HP: {Health:F1}).");
            }

            if (effect.HealPerTurn > 0 && IsAlive)
            {
                var before = Health;
                Heal(effect.HealPerTurn);
                var healed = Health - before;
                if (healed > 0)
                    messages.Add($"[Ефект] {Name} відновлює {healed:F1} HP від '{effect.Name}' (HP: {Health:F1}).");
            }

            effect.RemainingTurns--;
            if (effect.RemainingTurns <= 0)
            {
                _activeEffects.Remove(effect);
                messages.Add($"[Ефект] '{effect.Name}' на {Name} завершився.");
            }
        }

        return messages;
    }

    public void AddActionPoints(double amount)
    {
        ActionPoints = Math.Max(0, ActionPoints + amount);
    }

    public void ConsumeActionPoints(double cost = 100.0)
    {
        ActionPoints = Math.Max(0, ActionPoints - cost);
    }

    public void SetActionPoints(double ap)
    {
        ActionPoints = Math.Max(0, ap);
    }

    public void SetExactState(double health, double maxHealth, double power, double armor, double speed, double actionPoints)
    {
        MaxHealth = Math.Max(1, maxHealth);
        Health = Math.Clamp(health, 0, MaxHealth);
        Power = power;
        BaseArmor = Math.Max(0, armor);
        BaseSpeed = Math.Max(10, speed);
        ActionPoints = Math.Max(0, actionPoints);
    }

    public void Speak(string message)
    {
        Mediator?.Broadcast(this, message);
    }

    public string Render(IRenderer<Character> renderer)
    {
        return renderer.Transform(this);
    }

    public void AttachObserver(ICharacterObserver observer)
    {
        if (observer != null && !_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void DetachObserver(ICharacterObserver observer)
    {
        if (observer != null)
            _observers.Remove(observer);
    }

    public CharacterMemento Save()
    {
        return new CharacterMemento(
            Name,
            Health,
            Power,
            Resistance,
            Abilities,
            Items,
            MaxHealth,
            BaseArmor,
            BaseSpeed,
            ActionPoints,
            _activeEffects);
    }

    public void Restore(CharacterMemento memento)
    {
        ArgumentNullException.ThrowIfNull(memento);

        var oldHealth = Health;
        MaxHealth = Math.Max(memento.MaxHealth, 1);
        Health = memento.Health;
        Power = memento.Power;
        BaseArmor = memento.BaseArmor;
        BaseSpeed = memento.BaseSpeed;
        ActionPoints = memento.ActionPoints;
        IsDefending = false;

        Abilities.Clear();
        Abilities.AddRange(memento.Abilities.Select(a => a.Clone()));

        Items.Clear();
        Items.AddRange(memento.Items.Select(i => i.Clone()));

        _activeEffects.Clear();
        _activeEffects.AddRange(memento.ActiveEffects.Select(e => e.Clone()));

        if (Math.Abs(oldHealth - Health) > 0.001)
        {
            foreach (var observer in _observers.ToList())
            {
                observer.OnHealthChanged(this, oldHealth, Health);
            }
        }
    }
}

public record ActionExecutionResult(
    ActionId ActionId,
    string ActionName,
    string? AbilityName,
    double DamageDealt,
    double HealAmount,
    string? EffectApplied,
    double TargetHealthBefore,
    double TargetHealthAfter,
    string Breakdown
);
