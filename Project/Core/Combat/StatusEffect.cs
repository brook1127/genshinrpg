namespace App.Core.Combat;

public enum EffectKind
{
    Buff = 0,
    Debuff = 1
}

public class StatusEffect
{
    public string Name { get; }
    public EffectKind Kind { get; }
    public int DurationTurns { get; }
    public int RemainingTurns { get; set; }

    public double FlatDamageBonus { get; }
    public double ProficiencyBonus { get; }
    public double DamageDebility { get; }
    public double ArmorMod { get; }
    public double ResistanceMod { get; }
    public double SpeedMod { get; }
    public double DamagePerTurn { get; }
    public double HealPerTurn { get; }

    public StatusEffect(
        string name,
        EffectKind kind,
        int durationTurns,
        double flatDamageBonus = 0,
        double proficiencyBonus = 0,
        double damageDebility = 0,
        double armorMod = 0,
        double resistanceMod = 0,
        double speedMod = 0,
        double damagePerTurn = 0,
        double healPerTurn = 0)
    {
        Name = name;
        Kind = kind;
        DurationTurns = Math.Max(1, durationTurns);
        RemainingTurns = DurationTurns;
        FlatDamageBonus = flatDamageBonus;
        ProficiencyBonus = proficiencyBonus;
        DamageDebility = damageDebility;
        ArmorMod = armorMod;
        ResistanceMod = resistanceMod;
        SpeedMod = speedMod;
        DamagePerTurn = damagePerTurn;
        HealPerTurn = healPerTurn;
    }

    public StatusEffect Clone() => new(
        Name,
        Kind,
        DurationTurns,
        FlatDamageBonus,
        ProficiencyBonus,
        DamageDebility,
        ArmorMod,
        ResistanceMod,
        SpeedMod,
        DamagePerTurn,
        HealPerTurn)
    {
        RemainingTurns = RemainingTurns
    };
}
