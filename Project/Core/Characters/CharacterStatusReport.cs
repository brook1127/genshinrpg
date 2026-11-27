using System.Text;
using App.Core.Combat;

namespace App.Core.Characters;

public record CharacterStatusReport(
    string Name,
    bool IsAlive,
    double Health,
    double MaxHealth,
    double Power,
    double Armor,
    double EffectiveResistance,
    double Speed,
    double ActionPoints,
    bool IsDefending,
    string StrategyName,
    IReadOnlyList<StatusEffect> ActiveEffects)
{
    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Статус: {Name} [{(IsAlive ? "Живий" : "Переможений")}]");
        sb.AppendLine($"  HP: {Health:F1}/{MaxHealth:F1} | Сила: {Power:F1} | Броня: {Armor:F1} | Опір: {EffectiveResistance * 100:F0}% | Швидкість: {Speed:F0} (AP: {ActionPoints:F0})");
        sb.AppendLine($"  Стратегія: {StrategyName}{(IsDefending ? " | У захисній стійці" : "")}");
        if (ActiveEffects.Count > 0)
        {
            var effects = string.Join(", ", ActiveEffects.Select(e => $"{e.Name} ({e.Kind}, {e.RemainingTurns} х.)"));
            sb.AppendLine($"  Ефекти: {effects}");
        }
        else
        {
            sb.AppendLine("  Ефекти: немає");
        }
        return sb.ToString().TrimEnd();
    }
}
