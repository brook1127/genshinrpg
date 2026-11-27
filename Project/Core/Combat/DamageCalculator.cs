using App.Core.Characters;

namespace App.Core.Combat;

public static class DamageCalculator
{
    public static DamageCalculationResult Calculate(
        DamageType damageType,
        Character attacker,
        Character target,
        Ability? ability = null,
        double strategyMultiplier = 1.0,
        double extraResistancePenetration = 0.0)
    {
        return damageType switch
        {
            DamageType.Magic => CalculateMagic(attacker, target, ability, strategyMultiplier, extraResistancePenetration),
            DamageType.True => CalculateTrue(attacker, target, ability, strategyMultiplier),
            _ => CalculatePhysical(attacker, target, ability, strategyMultiplier, extraResistancePenetration)
        };
    }

    public static DamageCalculationResult CalculatePhysical(
        Character attacker,
        Character target,
        Ability? ability = null,
        double strategyMultiplier = 1.0,
        double extraResistancePenetration = 0.0)
    {
        var baseDmg = (ability?.Power ?? attacker.Power) * strategyMultiplier;
        var armor = Math.Max(0.0, target.Armor);
        var afterArmor = Math.Max(0.0, baseDmg - armor);

        var resTgt = Math.Clamp(target.EffectiveResistance, 0.0, 1.0);
        var resPen = attacker.Profile.TotalResistancePenetration + (ability?.ResistancePenetration ?? 0.0) + extraResistancePenetration;
        var resFactor = Math.Max(0.0, 1.0 - resTgt + resPen);

        var (bonusFlat, bonusProf, debility, profFactor) = GatherModifiers(attacker, ability);

        if (afterArmor <= 0.0)
        {
            return new DamageCalculationResult(
                DamageType.Physical,
                baseDmg,
                armor,
                0.0,
                resTgt,
                resPen,
                resFactor,
                bonusFlat,
                bonusProf,
                debility,
                profFactor,
                0.0,
                WasBlockedByArmor: true,
                Breakdown: $"Броня {armor:F1} повністю перекрила фізичну шкоду {baseDmg:F1} -> 0.0"
            );
        }

        var finalDmg = Math.Max(0.0, (afterArmor * resFactor + bonusFlat) * profFactor);
        var summary = $"Фіз. шкода: (max(0, {baseDmg:F1}-{armor:F1})*{resFactor:F2} + {bonusFlat:F1}) * {profFactor:F2} = {finalDmg:F1}";

        return new DamageCalculationResult(
            DamageType.Physical,
            baseDmg,
            armor,
            afterArmor,
            resTgt,
            resPen,
            resFactor,
            bonusFlat,
            bonusProf,
            debility,
            profFactor,
            finalDmg,
            WasBlockedByArmor: false,
            Breakdown: summary
        );
    }

    public static DamageCalculationResult CalculateMagic(
        Character attacker,
        Character target,
        Ability? ability = null,
        double strategyMultiplier = 1.0,
        double extraResistancePenetration = 0.0)
    {
        var dmgFlat = (ability?.Power ?? attacker.Power) * strategyMultiplier;
        var resTgt = Math.Clamp(target.EffectiveResistance, 0.0, 1.0);
        var resPen = attacker.Profile.TotalResistancePenetration + (ability?.ResistancePenetration ?? 0.0) + extraResistancePenetration;
        var resFactor = Math.Max(0.0, 1.0 - resTgt + resPen);

        var (bonusFlat, bonusProf, debility, profFactor) = GatherModifiers(attacker, ability);

        var finalDmg = Math.Max(0.0, (dmgFlat * resFactor + bonusFlat) * profFactor);
        var summary = $"Маг. шкода (ігнорує броню): ({dmgFlat:F1}*{resFactor:F2} + {bonusFlat:F1}) * max(0, {bonusProf:F2}-{debility:F2}) = {finalDmg:F1}";

        return new DamageCalculationResult(
            DamageType.Magic,
            dmgFlat,
            0.0,
            dmgFlat,
            resTgt,
            resPen,
            resFactor,
            bonusFlat,
            bonusProf,
            debility,
            profFactor,
            finalDmg,
            WasBlockedByArmor: false,
            Breakdown: summary
        );
    }

    public static DamageCalculationResult CalculateTrue(
        Character attacker,
        Character target,
        Ability? ability = null,
        double strategyMultiplier = 1.0)
    {
        var baseDmg = (ability?.Power ?? attacker.Power) * strategyMultiplier;
        var (bonusFlat, bonusProf, debility, profFactor) = GatherModifiers(attacker, ability);
        var finalDmg = Math.Max(0.0, (baseDmg + bonusFlat) * profFactor);

        return new DamageCalculationResult(
            DamageType.True,
            baseDmg,
            0.0,
            baseDmg,
            0.0,
            0.0,
            1.0,
            bonusFlat,
            bonusProf,
            debility,
            profFactor,
            finalDmg,
            WasBlockedByArmor: false,
            Breakdown: $"Чиста шкода: ({baseDmg:F1} + {bonusFlat:F1}) * {profFactor:F2} = {finalDmg:F1}"
        );
    }

    private static (double bonusFlat, double bonusProf, double debility, double profFactor) GatherModifiers(
        Character attacker,
        Ability? ability)
    {
        var itemFlat = attacker.Profile.TotalFlatDamageBonus;
        var skillFlat = ability?.FlatBonus ?? 0.0;
        var buffFlat = attacker.ActiveEffects
            .Where(e => e.Kind == EffectKind.Buff)
            .Sum(e => e.FlatDamageBonus);
        var bonusFlat = itemFlat + skillFlat + buffFlat;

        var itemProf = attacker.Profile.TotalProficiencyBonus;
        var skillProf = ability?.ProficiencyBonus ?? 0.0;
        var buffProf = attacker.ActiveEffects
            .Where(e => e.Kind == EffectKind.Buff)
            .Sum(e => e.ProficiencyBonus);
        var bonusProf = 1.0 + itemProf + skillProf + buffProf;

        var debility = attacker.ActiveEffects
            .Where(e => e.Kind == EffectKind.Debuff)
            .Sum(e => e.DamageDebility);

        var profFactor = Math.Max(0.0, bonusProf - debility);
        return (bonusFlat, bonusProf, debility, profFactor);
    }
}
