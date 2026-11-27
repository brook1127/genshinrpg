using System.Globalization;
using System.Text.Json;

namespace App.Core.Catalog;

public class GenshinCharacterJsonParser : ICharacterJsonParser
{
    private const string DefaultBaseUrl = "https://genshin.jmp.blue";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly string _baseUrl;

    public GenshinCharacterJsonParser(string baseUrl = DefaultBaseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public IReadOnlyList<string> ParseCharacterIds(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("JSON списку персонажів не може бути порожнім.", nameof(json));

        try
        {
            var list = JsonSerializer.Deserialize<List<string>>(json, JsonOptions);
            return list?.Where(s => !string.IsNullOrWhiteSpace(s))
                       .Select(s => s.Trim())
                       .ToList()
                   ?? [];
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Некоректний формат JSON списку персонажів: {ex.Message}", ex);
        }
    }

    public CatalogCharacterModel ParseCharacter(string json, string? id = null)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("JSON персонажа не може бути порожнім.", nameof(json));

        GenshinApiCharacterRaw? raw;
        try
        {
            raw = JsonSerializer.Deserialize<GenshinApiCharacterRaw>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Некоректний JSON об'єкта персонажа: {ex.Message}", ex);
        }

        if (raw == null || string.IsNullOrWhiteSpace(raw.Name))
            throw new FormatException("У JSON персонажа відсутнє обов'язкове поле 'name'.");

        return MapToModel(raw, id);
    }

    public IReadOnlyList<CatalogCharacterModel> ParseCharacterArray(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("JSON масиву персонажів не може бути порожнім.", nameof(json));

        try
        {
            var rawList = JsonSerializer.Deserialize<List<GenshinApiCharacterRaw>>(json, JsonOptions) ?? [];
            return rawList
                .Where(r => !string.IsNullOrWhiteSpace(r.Name))
                .Select(r => MapToModel(r, null))
                .ToList();
        }
        catch (JsonException ex)
        {
            throw new FormatException($"Некоректний JSON масиву персонажів: {ex.Message}", ex);
        }
    }

    private CatalogCharacterModel MapToModel(GenshinApiCharacterRaw raw, string? explicitId)
    {
        var name = raw.Name!.Trim();
        var slug = !string.IsNullOrWhiteSpace(explicitId)
            ? explicitId.Trim().ToLowerInvariant()
            : ToSlug(name);

        var stats = ExtractStats(raw);

        var skills = (raw.SkillTalents ?? [])
            .Select(t => new CatalogTalentInfo(
                Name: t.Name ?? "Невідома навичка",
                Unlock: t.Unlock ?? "Active",
                Type: t.Type ?? "SKILL",
                Description: NormalizeText(t.Description),
                Upgrades: (t.Upgrades ?? [])
                    .Where(u => !string.IsNullOrWhiteSpace(u.Name))
                    .ToDictionary(u => u.Name!, u => u.Value ?? string.Empty)
            ))
            .ToList();

        var passives = (raw.PassiveTalents ?? [])
            .Select(p => new CatalogTalentInfo(
                Name: p.Name ?? "Пасивний талант",
                Unlock: p.Unlock ?? $"Level {p.Level ?? 1}",
                Type: "PASSIVE",
                Description: NormalizeText(p.Description),
                Upgrades: new Dictionary<string, string>()
            ))
            .ToList();

        var constellations = (raw.Constellations ?? [])
            .Select((c, idx) => new CatalogConstellationInfo(
                Level: c.Level ?? (idx + 1),
                Name: c.Name ?? $"Сузір'я {idx + 1}",
                Unlock: c.Unlock ?? $"Constellation Lv. {idx + 1}",
                Description: NormalizeText(c.Description)
            ))
            .OrderBy(c => c.Level)
            .ToList();

        return new CatalogCharacterModel
        {
            Id = slug,
            Name = name,
            Title = raw.Title?.Trim() ?? string.Empty,
            Rarity = raw.Rarity > 0 ? raw.Rarity : 4,
            Element = raw.Vision?.Trim() ?? raw.VisionKey?.Trim() ?? "None",
            WeaponType = raw.Weapon?.Trim() ?? raw.WeaponType?.Trim() ?? "Sword",
            Gender = raw.Gender?.Trim() ?? "Unknown",
            Nation = raw.Nation?.Trim() ?? "Unknown",
            Affiliation = raw.Affiliation?.Trim() ?? "Independent",
            SpecialDish = raw.SpecialDish?.Trim() ?? string.Empty,
            ConstellationName = raw.Constellation?.Trim() ?? string.Empty,
            Birthday = FormatBirthday(raw.Birthday),
            ReleaseDate = raw.Release?.Trim() ?? string.Empty,
            Description = NormalizeText(raw.Description),
            IconUrl = $"{_baseUrl}/characters/{slug}/icon-big",
            PortraitUrl = $"{_baseUrl}/characters/{slug}/portrait",
            CardUrl = $"{_baseUrl}/characters/{slug}/card",
            Stats = stats,
            SkillTalents = skills,
            PassiveTalents = passives,
            Constellations = constellations
        };
    }

    private static CatalogStatSummary ExtractStats(GenshinApiCharacterRaw raw)
    {
        var lastRow = raw.AscensionMaterials?.AscensionData?.LastOrDefault();

        var baseHp = ParseNumber(lastRow?.BaseHP, fallback: raw.Rarity >= 5 ? 12000 : 10000);
        var baseAtk = ParseNumber(lastRow?.BaseAtk, fallback: raw.Rarity >= 5 ? 300 : 220);
        var baseDef = ParseNumber(lastRow?.BaseDef, fallback: raw.Rarity >= 5 ? 720 : 600);
        var critRate = ParsePercent(lastRow?.CritRate, fallback: 0.05);

        var gameHp = Math.Round(Math.Max(80, baseHp / 85.0), 1);
        var gamePower = Math.Round(Math.Max(16, baseAtk / 9.5), 1);
        var gameArmor = Math.Round(Math.Max(2, baseDef / 110.0), 1);
        var gameResist = Math.Round(Math.Clamp(0.05 + baseDef / 6000.0, 0.05, 0.35), 2);
        var gameSpeed = (raw.Weapon ?? string.Empty).ToLowerInvariant() switch
        {
            "sword" => 135,
            "bow" => 140,
            "polearm" => 130,
            "catalyst" => 115,
            "claymore" => 100,
            _ => 110
        };

        return new CatalogStatSummary(
            BaseHp: baseHp,
            BaseAtk: baseAtk,
            BaseDef: baseDef,
            CritRate: critRate,
            GameHp: gameHp,
            GamePower: gamePower,
            GameArmor: gameArmor,
            GameResistance: gameResist,
            GameSpeed: gameSpeed
        );
    }

    private static double ParseNumber(string? text, double fallback)
    {
        if (string.IsNullOrWhiteSpace(text))
            return fallback;

        var cleaned = text.Replace(",", "").Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)
            ? val
            : fallback;
    }

    private static double ParsePercent(string? text, double fallback)
    {
        if (string.IsNullOrWhiteSpace(text))
            return fallback;

        var cleaned = text.Replace("%", "").Replace(",", "").Trim();
        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)
            ? Math.Round(val / 100.0, 4)
            : fallback;
    }

    private static string FormatBirthday(string? birthday)
    {
        if (string.IsNullOrWhiteSpace(birthday))
            return string.Empty;

        var trimmed = birthday.Trim();
        return trimmed.StartsWith("0000-", StringComparison.Ordinal)
            ? trimmed[5..]
            : trimmed;
    }

    private static string NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;
        return text.Replace("\r\n", "\n").Trim();
    }

    private static string ToSlug(string name)
    {
        if (name.Equals("Raiden Shogun", StringComparison.OrdinalIgnoreCase))
            return "raiden";

        return name.Trim().ToLowerInvariant().Replace(' ', '-');
    }
}
