namespace App.Core.Characters;

public class CharacterProfile
{
    public string Name { get; }
    public string Title { get; set; }
    public string Element { get; set; }
    public string GraphicUrl { get; set; }
    public string? LocalGraphicPath { get; set; }

    public double BaseHealth { get; }
    public double BaseDamage { get; }
    public double BaseArmor { get; }
    public double BaseResistance { get; }
    public double BaseSpeed { get; }

    public List<Item> Items { get; } = [];
    public List<Ability> Abilities { get; } = [];

    public CharacterProfile(
        string name,
        double baseHealth,
        double baseDamage,
        double baseArmor = 0,
        double baseResistance = 0,
        double baseSpeed = 100,
        string? graphicUrl = null,
        string? element = null,
        string? title = null)
    {
        Name = name;
        BaseHealth = baseHealth;
        BaseDamage = baseDamage;
        BaseArmor = Math.Max(0, baseArmor);
        BaseResistance = Math.Clamp(baseResistance, 0.0, 0.95);
        BaseSpeed = Math.Max(10, baseSpeed);
        GraphicUrl = graphicUrl ?? $"https://assets.genshin-rpg.local/avatars/{name.ToLowerInvariant().Replace(' ', '_')}.png";
        Element = element ?? "Neutral";
        Title = title ?? string.Empty;
    }

    public void AddItem(Item item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Items.Add(item);
    }

    public void AddAbility(Ability ability)
    {
        ArgumentNullException.ThrowIfNull(ability);
        Abilities.Add(ability);
    }

    public double TotalHpBonus => Items.Sum(i => i.HpMod);
    public double TotalPowerBonus => Items.Sum(i => i.PowerMod);
    public double TotalArmorBonus => Items.Sum(i => i.ArmorMod);
    public double TotalSpeedBonus => Items.Sum(i => i.SpeedMod);
    public double TotalResistanceBonus => Items.Sum(i => i.ResistanceMod);
    public double TotalFlatDamageBonus => Items.Sum(i => i.FlatDamageBonus);
    public double TotalProficiencyBonus => Items.Sum(i => i.ProficiencyBonus);
    public double TotalResistancePenetration => Items.Sum(i => i.ResistancePenetration);
}
