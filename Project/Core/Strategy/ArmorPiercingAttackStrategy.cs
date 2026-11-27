namespace App.Core.Strategy;

public class ArmorPiercingAttackStrategy : IAttackStrategy
{
    public string StrategyName => "Бронебійна / Магічна атака";

    public double CalculateDamage(double attackerPower, double targetResistance)
    {

        return attackerPower;
    }
}
