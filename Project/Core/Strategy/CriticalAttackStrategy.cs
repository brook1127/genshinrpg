namespace App.Core.Strategy;

public class CriticalAttackStrategy(double multiplier = 2.0) : IAttackStrategy
{
    public double Multiplier { get; } = multiplier > 1.0 ? multiplier : 2.0;

    public string StrategyName => $"Критична атака (x{Multiplier:F1})";

    public double CalculateDamage(double attackerPower, double targetResistance)
    {
        var clampedRes = Math.Clamp(targetResistance, 0.0, 1.0);
        return (attackerPower * Multiplier) * (1.0 - clampedRes);
    }
}
