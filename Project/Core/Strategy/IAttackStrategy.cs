namespace App.Core.Strategy;

public interface IAttackStrategy
{
    string StrategyName { get; }
    double CalculateDamage(double attackerPower, double targetResistance);
}
