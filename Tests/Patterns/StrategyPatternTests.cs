using App.Core.Characters;
using App.Core.Strategy;
using Xunit;

namespace Tests.Patterns;

public class StrategyPatternTests
{
    [Fact]
    public void StandardAttackStrategy_ShouldApplyTargetResistance()
    {

        var strategy = new StandardAttackStrategy();
        const double power = 50.0;
        const double resistance = 0.20;

        var damage = strategy.CalculateDamage(power, resistance);

        Assert.Equal(40.0, damage);
    }

    [Fact]
    public void CriticalAttackStrategy_ShouldMultiplyPowerBeforeResistance()
    {

        var strategy = new CriticalAttackStrategy(multiplier: 2.5);
        const double power = 40.0;
        const double resistance = 0.10;

        var damage = strategy.CalculateDamage(power, resistance);

        Assert.Equal(90.0, damage);
    }

    [Fact]
    public void ArmorPiercingAttackStrategy_ShouldIgnoreResistanceCompletely()
    {

        var strategy = new ArmorPiercingAttackStrategy();
        const double power = 60.0;
        const double highResistance = 0.75;

        var damage = strategy.CalculateDamage(power, highResistance);

        Assert.Equal(60.0, damage);
    }

    [Fact]
    public void ChangingCharacterStrategy_AtRuntime_ShouldVaryDamage()
    {

        var attacker = new Character("Снайпер", 100, 50, 0);
        var target = new Character("Броньовик", 200, 10, 0.5);

        attacker.SetAttackStrategy(new StandardAttackStrategy());
        var dmgStandard = attacker.AttackStrategy.CalculateDamage(attacker.Power, target.Resistance);
        Assert.Equal(25.0, dmgStandard);

        attacker.SetAttackStrategy(new ArmorPiercingAttackStrategy());
        var dmgPiercing = attacker.AttackStrategy.CalculateDamage(attacker.Power, target.Resistance);
        Assert.Equal(50.0, dmgPiercing);

        attacker.SetAttackStrategy(new CriticalAttackStrategy(2.0));
        var dmgCritical = attacker.AttackStrategy.CalculateDamage(attacker.Power, target.Resistance);
        Assert.Equal(50.0, dmgCritical);
    }
}
