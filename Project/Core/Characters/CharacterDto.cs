using System.Text;
using App.Infra.Display;

namespace App.Core.Characters;

public class CharacterDto(Character character) : IDisplayable
{
    public string Name { get; set; } = character.Name;
    public double Health { get; set; } = character.Health;
    public double MaxHealth { get; set; } = character.MaxHealth;
    public double Power { get; set; } = character.Power;
    public double Armor { get; set; } = character.Armor;
    public double Speed { get; set; } = character.Speed;
    public double Resistance { get; set; } = character.Resistance;
    public string GraphicUrl { get; set; } = character.GraphicUrl;
    public List<string> Skills { get; set; } = character.Abilities.Select(a => a.Name).ToList();
    public List<string> Inventory { get; set; } = character.Items.Select(i => i.Name).ToList();

    public string Render()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"[КАРТКА ПЕРСОНАЖА: {Name}]");
        sb.AppendLine($"  • здоров'я (HP)  : {Health:F1}");
        sb.AppendLine($"  • базова сила     : {Power:F1}");
        sb.AppendLine($"  • броня           : {Armor:F1}");
        sb.AppendLine($"  • швидкість       : {Speed:F0}");
        sb.AppendLine($"  • поглинання урону: {Resistance * 100:F0}%");
        sb.AppendLine($"  • здібності       : {(Skills.Count > 0 ? string.Join(", ", Skills) : "відсутні")}");
        sb.AppendLine($"  • спорядження     : {(Inventory.Count > 0 ? string.Join(", ", Inventory) : "порожньо")}");
        return sb.ToString();
    }
}
