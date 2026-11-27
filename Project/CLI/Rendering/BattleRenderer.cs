using System.Text;
using App.CLI.Graphics;
using App.Core.Characters;

namespace App.CLI.Rendering;

public record BattleState(Character Player, Character Opponent, int Round, string LastAction, string Outcome = "");

public class BattleRenderer : IRenderer<BattleState>
{
    public bool CanRender(object target) => target is BattleState;

    public string Transform(BattleState s)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Раунд {s.Round}");
        sb.AppendLine($"{s.Player.Name} (Швд:{s.Player.Speed:F0}, Бр:{s.Player.Armor:F0}): {s.Player.Health:F0}/{s.Player.MaxHealth:F0} {CLIGraphic.HpBar(s.Player.Health, s.Player.MaxHealth, 15)}");
        sb.AppendLine($"{s.Opponent.Name} (Швд:{s.Opponent.Speed:F0}, Бр:{s.Opponent.Armor:F0}): {s.Opponent.Health:F0}/{s.Opponent.MaxHealth:F0} {CLIGraphic.HpBar(s.Opponent.Health, s.Opponent.MaxHealth, 15)}");
        if (!string.IsNullOrWhiteSpace(s.LastAction))
            sb.AppendLine(s.LastAction);
        if (!string.IsNullOrWhiteSpace(s.Outcome))
            sb.AppendLine(s.Outcome);
        return sb.ToString();
    }
}
