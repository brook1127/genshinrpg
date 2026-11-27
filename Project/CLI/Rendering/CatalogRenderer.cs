using System.Text;
using App.Core.Catalog;

namespace App.CLI.Rendering;

public class CatalogRenderer(IPortraitCacheService? portraitCache = null) : IRenderer<CatalogCharacterModel>
{
    private readonly IPortraitCacheService? _portraitCache = portraitCache;

    public bool CanRender(object target) => target is CatalogCharacterModel;

    public string Transform(CatalogCharacterModel c)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== {c.Name} ({c.RarityStars}) ===");
        if (!string.IsNullOrWhiteSpace(c.Title))
            sb.AppendLine($"  Титул:       {c.Title}");
        sb.AppendLine($"  ID:          {c.Id}");
        sb.AppendLine($"  Елемент:     {c.Element} | Зброя: {c.WeaponType}");
        sb.AppendLine($"  Регіон:      {c.Nation} | Фракція: {c.Affiliation}");
        sb.AppendLine($"  Сузір'я:     {c.ConstellationName} | День нар.: {(string.IsNullOrWhiteSpace(c.Birthday) ? "-" : c.Birthday)}");
        sb.AppendLine($"  Стати (API): BaseHP={c.Stats.BaseHp:F0}, BaseATK={c.Stats.BaseAtk:F0}, BaseDEF={c.Stats.BaseDef:F0}, Crit={c.Stats.CritRate * 100:F1}%");
        sb.AppendLine($"  Стати (RPG): HP={c.Stats.GameHp:F0}, Сила={c.Stats.GamePower:F1}, Броня={c.Stats.GameArmor:F1}, Опір={c.Stats.GameResistance * 100:F0}%, Швидкість={c.Stats.GameSpeed:F0}");
        sb.AppendLine($"  Портрет URL: {c.PortraitUrl}");

        var localPortrait = !string.IsNullOrWhiteSpace(c.LocalPortraitPath)
            ? c.LocalPortraitPath
            : _portraitCache?.GetCachedPortraitPath(c.Id, "portrait");

        if (!string.IsNullOrWhiteSpace(localPortrait) && File.Exists(localPortrait))
        {
            var size = new FileInfo(localPortrait).Length;
            sb.AppendLine($"  Локальний портрет (буфер): {localPortrait} ({size} байт)");
        }
        else if (_portraitCache != null)
        {
            sb.AppendLine($"  Локальний портрет (буфер): не завантажено (команда: catalog-portrait {c.Id})");
        }

        if (!string.IsNullOrWhiteSpace(c.Description))
            sb.AppendLine($"  Опис:        {c.Description}");

        if (c.SkillTalents.Count > 0)
        {
            sb.AppendLine("  Активні таланти:");
            foreach (var s in c.SkillTalents)
                sb.AppendLine($"    • {s.Name} [{s.Unlock}]");
        }

        if (c.PassiveTalents.Count > 0)
        {
            sb.AppendLine("  Пасивні таланти:");
            foreach (var p in c.PassiveTalents)
                sb.AppendLine($"    • {p.Name} [{p.Unlock}]");
        }

        return sb.ToString().TrimEnd();
    }
}
