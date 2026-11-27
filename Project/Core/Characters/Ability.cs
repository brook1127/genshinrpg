using App.Core.Combat;

namespace App.Core.Characters;

public class Ability(
    string name,
    double power,
    DamageType damageType = DamageType.Physical,
    double flatBonus = 0,
    double proficiencyBonus = 0,
    double resistancePenetration = 0,
    double healAmount = 0,
    StatusEffect? appliedEffect = null,
    bool targetsSelf = false,
    string? description = null)
{
    public string Name { get; } = name;
    public double Power { get; } = power;
    public DamageType DamageType { get; } = damageType;
    public double FlatBonus { get; } = flatBonus;
    public double ProficiencyBonus { get; } = proficiencyBonus;
    public double ResistancePenetration { get; } = resistancePenetration;
    public double HealAmount { get; } = healAmount;
    public StatusEffect? AppliedEffect { get; } = appliedEffect;
    public bool TargetsSelf { get; } = targetsSelf;
    public string? Description { get; } = description;

    public Ability Clone() => new(
        Name,
        Power,
        DamageType,
        FlatBonus,
        ProficiencyBonus,
        ResistancePenetration,
        HealAmount,
        AppliedEffect?.Clone(),
        TargetsSelf,
        Description);
}
