using System.Windows.Media;
using App.Core.Catalog;
using Genshin.Gui.Mvvm;
using Genshin.Gui.Services;

namespace Genshin.Gui.ViewModels;

public sealed class CatalogCharacterCardViewModel : ObservableObject
{
    private ImageSource? _portraitImage;
    private string _portraitBadgeText = "Офлайн-портрет";
    private string _resolvedPortraitSource = string.Empty;
    private bool _isPortraitCached;
    private bool _isImportedToGame;
    private bool _isSelected;

    public CatalogCharacterModel Model { get; }

    public string Id => Model.Id;
    public string Name => Model.Name;
    public string Title => string.IsNullOrWhiteSpace(Model.Title) ? "Персонаж каталогу" : Model.Title;
    public string RarityStars => Model.RarityStars;
    public string Element => Model.Element;
    public string WeaponType => Model.WeaponType;
    public string Nation => Model.Nation;
    public string Affiliation => Model.Affiliation;
    public string ConstellationName => Model.ConstellationName;
    public string Birthday => string.IsNullOrWhiteSpace(Model.Birthday) ? "-" : Model.Birthday;
    public string ReleaseDate => string.IsNullOrWhiteSpace(Model.ReleaseDate) ? "-" : Model.ReleaseDate;
    public string SpecialDish => string.IsNullOrWhiteSpace(Model.SpecialDish) ? "-" : Model.SpecialDish;
    public string Description => Model.Description;
    public string PortraitUrl => Model.PortraitUrl;

    public string ShortServerInfo => $"{Element} · {WeaponType} · {Nation}";
    public string CombatPreview => $"HP {Model.Stats.GameHp:F0}  |  ATK {Model.Stats.GamePower:F1}  |  DEF {Model.Stats.GameArmor:F1}  |  SPD {Model.Stats.GameSpeed:F0}";
    public string ApiStatsText => $"API (Lv.80): BaseHP {Model.Stats.BaseHp:F0} · BaseATK {Model.Stats.BaseAtk:F0} · BaseDEF {Model.Stats.BaseDef:F0} · CRIT {Model.Stats.CritRate * 100:F1}%";

    public string ElementAccentHex => Element.ToLowerInvariant() switch
    {
        "pyro" => "#E85D3F",
        "electro" => "#A86BF5",
        "geo" => "#E3A93C",
        "hydro" => "#3BA3EC",
        "cryo" => "#69D6EC",
        "anemo" => "#4ADE80",
        "dendro" => "#84CC16",
        _ => "#94A3B8"
    };

    public IReadOnlyList<CatalogTalentInfo> SkillTalents => Model.SkillTalents;
    public IReadOnlyList<CatalogTalentInfo> PassiveTalents => Model.PassiveTalents;
    public IReadOnlyList<CatalogConstellationInfo> Constellations => Model.Constellations;

    public ImageSource? PortraitImage
    {
        get => _portraitImage;
        private set => SetProperty(ref _portraitImage, value);
    }

    public string PortraitBadgeText
    {
        get => _portraitBadgeText;
        private set => SetProperty(ref _portraitBadgeText, value);
    }

    public string ResolvedPortraitSource
    {
        get => _resolvedPortraitSource;
        private set => SetProperty(ref _resolvedPortraitSource, value);
    }

    public bool IsPortraitCached
    {
        get => _isPortraitCached;
        private set => SetProperty(ref _isPortraitCached, value);
    }

    public bool IsImportedToGame
    {
        get => _isImportedToGame;
        set
        {
            if (SetProperty(ref _isImportedToGame, value))
            {
                OnPropertyChanged(nameof(ImportBadgeText));
            }
        }
    }

    public string ImportBadgeText => IsImportedToGame ? "У грі" : "Не в грі";

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public CatalogCharacterCardViewModel(CatalogCharacterModel model)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
    }

    public void RefreshPortrait(IPortraitCacheService cacheService, IPortraitImageLoader imageLoader)
    {
        var cachedPath = cacheService.GetCachedPortraitPath(Id, "portrait");
        if (!string.IsNullOrWhiteSpace(cachedPath))
        {
            Model.LocalPortraitPath = cachedPath;
        }
        else if (!string.IsNullOrWhiteSpace(Model.LocalPortraitPath) && !System.IO.File.Exists(Model.LocalPortraitPath))
        {
            Model.LocalPortraitPath = null;
        }

        var resolution = imageLoader.ResolvePortrait(Id, Model.LocalPortraitPath, cacheService);
        PortraitImage = resolution.Image;
        PortraitBadgeText = resolution.BadgeText;
        ResolvedPortraitSource = resolution.ResolvedSource;
        IsPortraitCached = resolution.SourceKind == PortraitSourceKind.LocalCache;
    }
}
