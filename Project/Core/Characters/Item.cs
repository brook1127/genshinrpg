namespace App.Core.Characters;

public class Item(
    string name,
    double hpMod,
    double powerMod,
    double armorMod = 0,
    double speedMod = 0,
    double flatDamageBonus = 0,
    double proficiencyBonus = 0,
    double resistancePenetration = 0,
    double resistanceMod = 0)
{
    public string Name { get; } = name;
    public double HpMod { get; } = hpMod;
    public double PowerMod { get; } = powerMod;
    public double ArmorMod { get; } = armorMod;
    public double SpeedMod { get; } = speedMod;
    public double FlatDamageBonus { get; } = flatDamageBonus;
    public double ProficiencyBonus { get; } = proficiencyBonus;
    public double ResistancePenetration { get; } = resistancePenetration;
    public double ResistanceMod { get; } = resistanceMod;

    public Item Clone() => new(
        Name,
        HpMod,
        PowerMod,
        ArmorMod,
        SpeedMod,
        FlatDamageBonus,
        ProficiencyBonus,
        ResistancePenetration,
        ResistanceMod);
}
