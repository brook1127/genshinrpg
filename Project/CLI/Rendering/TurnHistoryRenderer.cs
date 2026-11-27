using System.Text;
using App.Core.Combat;

namespace App.CLI.Rendering;

public class TurnHistoryRenderer : IRenderer<IReadOnlyList<Turn>>
{
    public bool CanRender(object target) => target is IReadOnlyList<Turn>;

    public string Transform(IReadOnlyList<Turn> turns)
    {
        if (turns.Count == 0)
            return "Історія кроків порожня. Запустіть бій через 'play' або 'start-battle'.";

        var sb = new StringBuilder();
        sb.AppendLine("=== ІСТОРІЯ КРОКІВ БОЮ ===");
        foreach (var turn in turns)
        {
            var queueNames = turn.ActionQueue.Count > 0
                ? string.Join(" -> ", turn.ActionQueue.Select(c => c.Name))
                : "не сформовано";
            sb.AppendLine($"[Крок {turn.TurnNumber}] Порядок дій: {queueNames}");

            foreach (var msg in turn.StatusMessages)
                sb.AppendLine($"  {msg}");

            if (turn.History.Count == 0)
            {
                sb.AppendLine("  (дій ще не виконано)");
                continue;
            }

            foreach (var rec in turn.History)
            {
                sb.AppendLine($"  #{rec.StepIndex} {rec.ActorName} -> {rec.TargetName} [{rec.ActionName}]: {rec.Breakdown} (HP цілі: {rec.TargetHealthBefore:F1} -> {rec.TargetHealthAfter:F1})");
            }
        }
        return sb.ToString().TrimEnd();
    }
}
