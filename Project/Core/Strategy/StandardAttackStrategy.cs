namespace App.Core.Strategy;

public class StandardAttackStrategy : IAttackStrategy
{
    public string StrategyName => "Звичайна атака";

    public double CalculateDamage(double attackerPower, double targetResistance)
    {
        var clampedRes = Math.Clamp(targetResistance, 0.0, 1.0);
        return attackerPower * (1.0 - clampedRes);
    }
}
