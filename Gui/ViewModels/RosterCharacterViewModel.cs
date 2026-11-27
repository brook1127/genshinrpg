using System.Windows.Media;
using App.CLI.Graphics;
using App.Core.Catalog;
using App.Core.Characters;
using Genshin.Gui.Mvvm;
using Genshin.Gui.Services;

namespace Genshin.Gui.ViewModels;

public sealed class RosterCharacterViewModel : ObservableObject
{
    public Character Character { get; }
    public ImageSource? PortraitImage { get; }
    public string PortraitBadgeText { get; }

    public string Name => Character.Name;
    public string Title => string.IsNullOrWhiteSpace(Character.Profile.Title) ? "Ігровий персонаж" : Character.Profile.Title;
    public string Element => Character.Profile.Element;
    public double Health => Character.Health;
    public double MaxHealth => Character.MaxHealth;
    public double HpPercent => Character.MaxHealth > 0 ? Math.Clamp(Character.Health / Character.MaxHealth * 100.0, 0, 100) : 0;
    public string HpText => $"{Character.Health:F0} / {Character.MaxHealth:F0} HP";
    public double Power => Character.Power;
    public double Armor => Character.Armor;
    public double Speed => Character.Speed;
    public string StatsSummary => $"ATK {Power:F0} · DEF {Armor:F0} · SPD {Speed:F0} · Опір {Character.EffectiveResistance * 100:F0}%";
    public string StrategyName => Character.AttackStrategy.StrategyName;
    public bool IsAlive => Character.IsAlive;
    public string StatusBadge => Character.IsAlive ? (Character.IsDefending ? "Захист" : "Готовий") : "Переможений";
    public string AbilitiesSummary => Character.Abilities.Count > 0 ? string.Join(", ", Character.Abilities.Select(a => a.Name)) : "Немає";
    public string ItemsSummary => Character.Items.Count > 0 ? string.Join(", ", Character.Items.Select(i => i.Name)) : "Немає";
    public string ActiveEffectsSummary => Character.ActiveEffects.Count > 0
        ? string.Join(", ", Character.ActiveEffects.Select(e => $"{e.Name} ({e.RemainingTurns})"))
        : "Немає";
    public string AsciiSprite => CLIGraphic.GetGraphic(Character.Name);

    public RosterCharacterViewModel(
        Character character,
        IPortraitCacheService cacheService,
        IPortraitImageLoader imageLoader)
    {
        Character = character ?? throw new ArgumentNullException(nameof(character));
        var resolved = imageLoader.ResolvePortrait(character.Name, character.LocalGraphicPath, cacheService);
        PortraitImage = resolved.Image;
        PortraitBadgeText = resolved.BadgeText;
    }

    public override string ToString() => $"{Name} ({HpText})";
}
