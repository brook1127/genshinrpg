using System.Text;
using App.Core.Characters;

namespace App.CLI.Rendering;

public class CharacterTableRenderer : IRenderer<IEnumerable<Character>>
{
    public bool CanRender(object target) => target is IEnumerable<Character>;

    public string Transform(IEnumerable<Character> characters)
    {
        var list = characters.ToList();
        if (list.Count == 0)
            return "Персонажів поки немає.";

        var sb = new StringBuilder();
        sb.AppendLine($"{"№",-3}{"Ім'я",-20}{"HP",-11}{"Сила",-7}{"Броня",-7}{"Швидк.",-8}{"Опір",-6}");
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            sb.AppendLine($"{i + 1,-3}{c.Name,-20}{c.Health.ToString("F0") + "/" + c.MaxHealth.ToString("F0"),-11}{c.Power,-7:F0}{c.Armor,-7:F0}{c.Speed,-8:F0}{c.EffectiveResistance * 100,-6:F0}");
        }
        return sb.ToString();
    }
}
