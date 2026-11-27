using App.Core.Characters;
using Xunit;

namespace Tests.Core.Characters;

public class CharacterTests
{
    [Fact]
    public void Constructor_ShouldInitializePropertiesCorrectly()
    {

        const string expectedName = "Лицар";
        const double expectedHp = 150.0;
        const double expectedPower = 35.0;
        const double expectedResistance = 0.15;

        var character = new Character(expectedName, expectedHp, expectedPower, expectedResistance);

        Assert.Equal(expectedName, character.Name);
        Assert.Equal(expectedHp, character.Health);
        Assert.Equal(expectedPower, character.Power);
        Assert.Equal(expectedResistance, character.Resistance);
        Assert.Empty(character.Abilities);
        Assert.Empty(character.Items);
    }

    [Fact]
    public void AddAbility_ShouldAddAbilityToAbilitiesList()
    {

        var character = new Character("Маг", 80, 45);
        var ability = new Ability("Вогняна куля", 60);

        character.AddAbility(ability);

        Assert.Single(character.Abilities);
        Assert.Contains(ability, character.Abilities);
        Assert.Equal("Вогняна куля", character.Abilities[0].Name);
        Assert.Equal(60, character.Abilities[0].Power);
    }

    [Fact]
    public void AddItem_ShouldAddItemAndModifyHealthAndPower()
    {

        var character = new Character("Воїн", 100, 20);
        var item = new Item("Меч полум'я", hpMod: 25, powerMod: 15);

        character.AddItem(item);

        Assert.Single(character.Items);
        Assert.Contains(item, character.Items);
        Assert.Equal(125, character.Health);
        Assert.Equal(35, character.Power);
    }

    [Fact]
    public void AddMultipleItems_ShouldAccumulateStatsProperly()
    {

        var character = new Character("Захисник", 100, 10);
        var item1 = new Item("Щит", hpMod: 50, powerMod: 0);
        var item2 = new Item("Кільце сили", hpMod: 10, powerMod: 20);

        character.AddItem(item1);
        character.AddItem(item2);

        Assert.Equal(2, character.Items.Count);
        Assert.Equal(160, character.Health);
        Assert.Equal(30, character.Power);
    }
}
