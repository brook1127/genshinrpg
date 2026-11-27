using System.Text;
using App.CLI.Graphics;
using App.Core.Catalog;
using App.Core.Characters;

namespace App.CLI.Rendering;

public class CharacterRenderer(IPortraitCacheService? portraitCache = null) : IRenderer<Character>
{
    private readonly IPortraitCacheService? _portraitCache = portraitCache;

    public bool CanRender(object target) => target is Character;

    public string Transform(Character c)
    {
        var sb = new StringBuilder();
        sb.AppendLine(c.Name);
        if (!string.IsNullOrWhiteSpace(c.Profile.Title))
            sb.AppendLine($"  Титул:       {c.Profile.Title} ({c.Profile.Element})");
        sb.AppendLine($"  URL графіки: {c.GraphicUrl}");

        var localGraphic = !string.IsNullOrWhiteSpace(c.LocalGraphicPath)
            ? c.LocalGraphicPath
            : _portraitCache?.GetCachedPortraitPath(c.Name, "portrait");

        if (!string.IsNullOrWhiteSpace(localGraphic) && File.Exists(localGraphic))
        {
            sb.AppendLine($"  Локальний кеш графіки: {localGraphic}");
        }

        sb.AppendLine($"  HP:          {c.Health:F0}/{c.MaxHealth:F0} {CLIGraphic.HpBar(c.Health, c.MaxHealth)}");
        sb.AppendLine($"  сила:        {c.Power:F1}");
        sb.AppendLine($"  броня:       {c.Armor:F1}");
        sb.AppendLine($"  швидкість:   {c.Speed:F0}");
        sb.AppendLine($"  опір:        {c.EffectiveResistance * 100:F0}%");
        sb.AppendLine($"  атака:       {c.AttackStrategy.GetType().Name}");
        sb.AppendLine($"  здібності:   {(c.Abilities.Count > 0 ? string.Join(", ", c.Abilities.Select(a => a.Name)) : "немає")}");
        sb.AppendLine($"  предмети:    {(c.Items.Count > 0 ? string.Join(", ", c.Items.Select(i => i.Name)) : "немає")}");
        if (c.ActiveEffects.Count > 0)
            sb.AppendLine($"  ефекти:      {string.Join(", ", c.ActiveEffects.Select(e => $"{e.Name}({e.RemainingTurns})"))}");
        sb.AppendLine();
        sb.AppendLine("  Консольна графіка (спрайт):");
        var graphic = CLIGraphic.GetGraphic(c.Name);
        foreach (var line in graphic.Split('\n'))
        {
            sb.AppendLine($"    {line}");
        }
        return sb.ToString();
    }
}
