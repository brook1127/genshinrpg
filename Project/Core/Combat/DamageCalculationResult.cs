namespace App.Core.Combat;

public record DamageCalculationResult(
    DamageType DamageType,
    double BaseDamage,
    double TargetArmor,
    double DamageAfterArmor,
    double TargetResistance,
    double ResistancePenetration,
    double ResistanceFactor,
    double BonusFlat,
    double BonusProficiency,
    double DebilityTotal,
    double ProficiencyFactor,
    double FinalDamage,
    bool WasBlockedByArmor,
    string Breakdown
);
