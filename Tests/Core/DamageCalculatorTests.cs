using App.Core.Characters;
using App.Core.Combat;
using App.Core.Strategy;

namespace Tests.Core.Combat;

public class DamageCalculatorTests
{
    [Fact]
    public void CalculatePhysical_WhenArmorExceedsDamage_BlocksCompletely()
    {
        var attacker = new Character("Новачок", 100, power: 15, resistance: 0);
        var defender = new Character("Танк", 200, power: 10, resistance: 0.2, armor: 20, speed: 100);

        var result = DamageCalculator.CalculatePhysical(attacker, defender);

        Assert.True(result.WasBlockedByArmor);
        Assert.Equal(0, result.FinalDamage);
    }

    [Fact]
    public void CalculatePhysical_AppliesArmorThenResistance()
    {
        var attacker = new Character("Мечник", 100, power: 50, resistance: 0);
        var defender = new Character("Лицар", 200, power: 15, resistance: 0.25, armor: 10, speed: 100);

        var result = DamageCalculator.CalculatePhysical(attacker, defender);

        Assert.False(result.WasBlockedByArmor);
        Assert.Equal(40, result.DamageAfterArmor);
        Assert.Equal(30, result.FinalDamage, precision: 4);
    }

    [Fact]
    public void CalculateMagic_IgnoresArmorAndAppliesPenetrationBonusesAndDebuffs()
    {
        var mage = new Character("Архімаг", 100, power: 40, resistance: 0.1);
        mage.AddItem(new Item("Посох вогню", hpMod: 0, powerMod: 0, flatDamageBonus: 5, proficiencyBonus: 0.10));
        mage.ApplyEffect(new StatusEffect("Підсилення магії", EffectKind.Buff, 2, flatDamageBonus: 2, proficiencyBonus: 0.10));
        mage.ApplyEffect(new StatusEffect("Прокляття слабкості", EffectKind.Debuff, 2, damageDebility: 0.10));

        var spell = new Ability("Вогняна буря", power: 40, DamageType.Magic, flatBonus: 3, resistancePenetration: 0.10);
        var tank = new Character("Голем", 300, power: 20, resistance: 0.30, armor: 500, speed: 90);

        var result = DamageCalculator.CalculateMagic(mage, tank, spell);

        Assert.Equal(0, result.TargetArmor);
        Assert.Equal(0.80, result.ResistanceFactor, precision: 4);
        Assert.Equal(10, result.BonusFlat, precision: 4);
        Assert.Equal(1.10, result.ProficiencyFactor, precision: 4);
        Assert.Equal(46.2, result.FinalDamage, precision: 4);
    }

    [Fact]
    public void CalculateMagic_WhenDebuffsExceedProficiency_ClampsDamageToZero()
    {
        var mage = new Character("Чаклун", 100, power: 50);
        mage.ApplyEffect(new StatusEffect("Параліч духу", EffectKind.Debuff, 2, damageDebility: 1.5));
        var target = new Character("Мішень", 100, power: 10);

        var result = DamageCalculator.CalculateMagic(mage, target);

        Assert.Equal(0, result.ProficiencyFactor);
        Assert.Equal(0, result.FinalDamage);
    }

    [Fact]
    public void MagicAttackStrategy_CalculatesWithPenetration()
    {
        var strat = new MagicAttackStrategy(resistancePenetration: 0.15);
        var dmg = strat.CalculateDamage(100, 0.40);

        Assert.Equal(75, dmg, precision: 4);
    }
}
