using App.Core.Characters;
using App.Core.Combat;

namespace App.Core.Memento;

public class CharacterMemento
{
    public string Name { get; }
    public double Health { get; }
    public double MaxHealth { get; }
    public double Power { get; }
    public double Resistance { get; }
    public double BaseArmor { get; }
    public double BaseSpeed { get; }
    public double ActionPoints { get; }
    public IReadOnlyList<Ability> Abilities { get; }
    public IReadOnlyList<Item> Items { get; }
    public IReadOnlyList<StatusEffect> ActiveEffects { get; }
    public DateTime Timestamp { get; }

    public CharacterMemento(
        string name,
        double health,
        double power,
        double resistance,
        IEnumerable<Ability> abilities,
        IEnumerable<Item> items,
        double? maxHealth = null,
        double baseArmor = 0,
        double baseSpeed = 100,
        double actionPoints = 0,
        IEnumerable<StatusEffect>? activeEffects = null)
    {
        Name = name;
        Health = health;
        MaxHealth = maxHealth ?? Math.Max(health, 1);
        Power = power;
        Resistance = resistance;
        BaseArmor = baseArmor;
        BaseSpeed = baseSpeed;
        ActionPoints = actionPoints;

        Abilities = abilities.Select(a => a.Clone()).ToList();
        Items = items.Select(i => i.Clone()).ToList();
        ActiveEffects = activeEffects?.Select(e => e.Clone()).ToList() ?? [];
        Timestamp = DateTime.UtcNow;
    }
}
