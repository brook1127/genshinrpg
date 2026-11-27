using App.Core.Characters;
using App.Core.Combat;

namespace App.Core.Catalog;

public record CatalogStatSummary(
    double BaseHp,
    double BaseAtk,
    double BaseDef,
    double CritRate,
    double GameHp,
    double GamePower,
    double GameArmor,
    double GameResistance,
    double GameSpeed
);

public record CatalogTalentInfo(
    string Name,
    string Unlock,
    string Type,
    string Description,
    IReadOnlyDictionary<string, string> Upgrades
);

public record CatalogConstellationInfo(
    int Level,
    string Name,
    string Unlock,
    string Description
);

public class CatalogCharacterModel
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public int Rarity { get; init; }
    public string RarityStars => new string('★', Math.Clamp(Rarity, 1, 5));
    public string Element { get; init; } = string.Empty;
    public string WeaponType { get; init; } = string.Empty;
    public string Gender { get; init; } = string.Empty;
    public string Nation { get; init; } = string.Empty;
    public string Affiliation { get; init; } = string.Empty;
    public string SpecialDish { get; init; } = string.Empty;
    public string ConstellationName { get; init; } = string.Empty;
    public string Birthday { get; init; } = string.Empty;
    public string ReleaseDate { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    public string IconUrl { get; init; } = string.Empty;
    public string PortraitUrl { get; init; } = string.Empty;
    public string CardUrl { get; init; } = string.Empty;
    public string? LocalPortraitPath { get; set; }

    public CatalogStatSummary Stats { get; init; } = new(10000, 250, 600, 0.05, 130, 28, 6, 0.12, 100);
    public IReadOnlyList<CatalogTalentInfo> SkillTalents { get; init; } = [];
    public IReadOnlyList<CatalogTalentInfo> PassiveTalents { get; init; } = [];
    public IReadOnlyList<CatalogConstellationInfo> Constellations { get; init; } = [];

    public IReadOnlyDictionary<string, object?> ToViewModelPayload() => new Dictionary<string, object?>
    {
        ["id"] = Id,
        ["name"] = Name,
        ["title"] = Title,
        ["rarity"] = Rarity,
        ["rarityStars"] = RarityStars,
        ["element"] = Element,
        ["weaponType"] = WeaponType,
        ["nation"] = Nation,
        ["affiliation"] = Affiliation,
        ["constellation"] = ConstellationName,
        ["birthday"] = Birthday,
        ["description"] = Description,
        ["iconUrl"] = IconUrl,
        ["portraitUrl"] = PortraitUrl,
        ["cardUrl"] = CardUrl,
        ["localPortraitPath"] = LocalPortraitPath,
        ["hp"] = Stats.GameHp,
        ["power"] = Stats.GamePower,
        ["armor"] = Stats.GameArmor,
        ["resistance"] = Stats.GameResistance,
        ["speed"] = Stats.GameSpeed,
        ["skills"] = SkillTalents.Select(s => s.Name).ToList(),
        ["passives"] = PassiveTalents.Select(p => p.Name).ToList(),
        ["constellationsCount"] = Constellations.Count
    };

    public CharacterProfile ToCharacterProfile()
    {
        var profile = new CharacterProfile(
            name: Name,
            baseHealth: Stats.GameHp,
            baseDamage: Stats.GamePower,
            baseArmor: Stats.GameArmor,
            baseResistance: Stats.GameResistance,
            baseSpeed: Stats.GameSpeed,
            graphicUrl: PortraitUrl,
            element: Element,
            title: Title
        );

        var signatureItem = WeaponType.ToLowerInvariant() switch
        {
            "claymore" => new Item("Дворучний меч", hpMod: 15, powerMod: 8, armorMod: 3, speedMod: -5, flatDamageBonus: 4),
            "polearm" => new Item("Спис духу", hpMod: 10, powerMod: 7, armorMod: 2, speedMod: 15, proficiencyBonus: 0.10),
            "catalyst" => new Item("Магічний каталізатор", hpMod: 5, powerMod: 6, armorMod: 1, speedMod: 10, flatDamageBonus: 6, proficiencyBonus: 0.15),
            "sword" => new Item("Клинок лицаря", hpMod: 10, powerMod: 6, armorMod: 2, speedMod: 20, resistancePenetration: 0.05),
            "bow" => new Item("Мисливський лук", hpMod: 5, powerMod: 7, armorMod: 1, speedMod: 25, resistancePenetration: 0.08),
            _ => new Item("Артефакт мандрівника", hpMod: 10, powerMod: 5, armorMod: 2, speedMod: 5)
        };
        profile.AddItem(signatureItem);

        foreach (var skill in SkillTalents)
        {
            var isNormal = string.Equals(skill.Type, "NORMAL_ATTACK", StringComparison.OrdinalIgnoreCase);
            var isBurst = string.Equals(skill.Type, "ELEMENTAL_BURST", StringComparison.OrdinalIgnoreCase);
            var isSupport = string.Equals(Element, "Hydro", StringComparison.OrdinalIgnoreCase) && !isNormal;
            var isGeoShield = string.Equals(Element, "Geo", StringComparison.OrdinalIgnoreCase) && string.Equals(skill.Type, "ELEMENTAL_SKILL", StringComparison.OrdinalIgnoreCase);

            if (isSupport && skill.Description.Contains("heal", StringComparison.OrdinalIgnoreCase))
            {
                profile.AddAbility(new Ability(
                    skill.Name,
                    power: Stats.GamePower * 1.1,
                    damageType: DamageType.Magic,
                    healAmount: 35,
                    appliedEffect: new StatusEffect($"{skill.Name} (Регенерація)", EffectKind.Buff, durationTurns: 2, healPerTurn: 10),
                    targetsSelf: true,
                    description: skill.Description
                ));
            }
            else if (isGeoShield)
            {
                profile.AddAbility(new Ability(
                    skill.Name,
                    power: Stats.GamePower * 1.2,
                    damageType: DamageType.Magic,
                    appliedEffect: new StatusEffect("Нефритовий щит", EffectKind.Buff, durationTurns: 3, armorMod: 8, resistanceMod: 0.10),
                    targetsSelf: true,
                    description: skill.Description
                ));
            }
            else
            {
                var dmgType = isNormal ? DamageType.Physical : DamageType.Magic;
                var mult = isBurst ? 1.65 : (isNormal ? 1.05 : 1.35);
                var flatBonus = isBurst ? 8.0 : (isNormal ? 0.0 : 4.0);
                var pen = isBurst ? 0.12 : 0.05;

                StatusEffect? effect = null;
                if (isBurst && string.Equals(Element, "Pyro", StringComparison.OrdinalIgnoreCase))
                {
                    effect = new StatusEffect("Підпалення", EffectKind.Debuff, durationTurns: 2, damagePerTurn: 8, damageDebility: 0.10);
                }
                else if (isBurst && string.Equals(Element, "Electro", StringComparison.OrdinalIgnoreCase))
                {
                    effect = new StatusEffect("Електрозаряд", EffectKind.Buff, durationTurns: 2, proficiencyBonus: 0.15, speedMod: 15);
                }
                else if (!isNormal && string.Equals(Element, "Cryo", StringComparison.OrdinalIgnoreCase))
                {
                    effect = new StatusEffect("Обмороження", EffectKind.Debuff, durationTurns: 2, speedMod: -25, damageDebility: 0.15);
                }

                profile.AddAbility(new Ability(
                    skill.Name,
                    power: Math.Round(Stats.GamePower * mult, 1),
                    damageType: dmgType,
                    flatBonus: flatBonus,
                    proficiencyBonus: isBurst ? 0.15 : 0.05,
                    resistancePenetration: pen,
                    appliedEffect: effect,
                    targetsSelf: effect?.Kind == EffectKind.Buff,
                    description: skill.Description
                ));
            }
        }

        return profile;
    }
}
