using System.Text.Json.Serialization;

namespace App.Core.Catalog;

public class GenshinApiCharacterRaw
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("vision")]
    public string? Vision { get; set; }

    [JsonPropertyName("weapon")]
    public string? Weapon { get; set; }

    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [JsonPropertyName("nation")]
    public string? Nation { get; set; }

    [JsonPropertyName("affiliation")]
    public string? Affiliation { get; set; }

    [JsonPropertyName("specialDish")]
    public string? SpecialDish { get; set; }

    [JsonPropertyName("rarity")]
    public int Rarity { get; set; }

    [JsonPropertyName("release")]
    public string? Release { get; set; }

    [JsonPropertyName("constellation")]
    public string? Constellation { get; set; }

    [JsonPropertyName("birthday")]
    public string? Birthday { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("vision_key")]
    public string? VisionKey { get; set; }

    [JsonPropertyName("weapon_type")]
    public string? WeaponType { get; set; }

    [JsonPropertyName("skillTalents")]
    public List<GenshinApiTalentRaw>? SkillTalents { get; set; }

    [JsonPropertyName("passiveTalents")]
    public List<GenshinApiTalentRaw>? PassiveTalents { get; set; }

    [JsonPropertyName("constellations")]
    public List<GenshinApiConstellationRaw>? Constellations { get; set; }

    [JsonPropertyName("ascension_materials")]
    public GenshinApiAscensionMaterialsRaw? AscensionMaterials { get; set; }
}

public class GenshinApiTalentRaw
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("unlock")]
    public string? Unlock { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonPropertyName("level")]
    public int? Level { get; set; }

    [JsonPropertyName("upgrades")]
    public List<GenshinApiUpgradeRaw>? Upgrades { get; set; }
}

public class GenshinApiUpgradeRaw
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("value")]
    public string? Value { get; set; }
}

public class GenshinApiConstellationRaw
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("unlock")]
    public string? Unlock { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("level")]
    public int? Level { get; set; }
}

public class GenshinApiAscensionMaterialsRaw
{
    [JsonPropertyName("ascension_data")]
    public List<GenshinApiAscensionRowRaw>? AscensionData { get; set; }
}

public class GenshinApiAscensionRowRaw
{
    [JsonPropertyName("AscensionPhase")]
    public string? AscensionPhase { get; set; }

    [JsonPropertyName("Level")]
    public string? Level { get; set; }

    [JsonPropertyName("BaseHP")]
    public string? BaseHP { get; set; }

    [JsonPropertyName("BaseAtk")]
    public string? BaseAtk { get; set; }

    [JsonPropertyName("BaseDef")]
    public string? BaseDef { get; set; }

    [JsonPropertyName("CRIT Rate")]
    public string? CritRate { get; set; }
}
