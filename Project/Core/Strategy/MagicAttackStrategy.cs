namespace App.Core.Strategy;

public class MagicAttackStrategy(double resistancePenetration = 0.0) : IAttackStrategy
{
    public double ResistancePenetration { get; } = Math.Max(0.0, resistancePenetration);

    public string StrategyName => ResistancePenetration > 0
        ? $"Магічна атака (пробиття опору +{ResistancePenetration * 100:F0}%)"
        : "Магічна атака";

    public double CalculateDamage(double attackerPower, double targetResistance)
    {
        var clampedRes = Math.Clamp(targetResistance, 0.0, 1.0);
        var resFactor = Math.Max(0.0, 1.0 - clampedRes + ResistancePenetration);
        return attackerPower * resFactor;
    }
}
