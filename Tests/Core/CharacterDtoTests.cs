using App.Core.Characters;
using Xunit;

namespace Tests.Core.Characters;

public class CharacterDtoTests
{
    [Fact]
    public void Render_WithFullData_ShouldFormatAllFields()
    {

        var character = new Character("Герой", 150, 30, 0.25);
        character.AddAbility(new Ability("Стрибок", 15));
        character.AddItem(new Item("Меч", 10, 5));
        var dto = new CharacterDto(character);

        var rendered = dto.Render();

        Assert.Contains("[КАРТКА ПЕРСОНАЖА: Герой]", rendered);
        Assert.Contains("здоров'я (HP)  : 160.0", rendered);
        Assert.Contains("базова сила     : 35.0", rendered);
        Assert.Contains("поглинання урону: 25%", rendered);
        Assert.Contains("Стрибок", rendered);
        Assert.Contains("Меч", rendered);
    }

    [Fact]
    public void Render_EmptyAbilitiesAndInventory_ShouldShowFallbacks()
    {

        var character = new Character("Новачок", 100, 10, 0);
        var dto = new CharacterDto(character);

        var rendered = dto.Render();

        Assert.Contains("здібності       : відсутні", rendered);
        Assert.Contains("спорядження     : порожньо", rendered);
        Assert.Contains("поглинання урону: 0%", rendered);
    }
}
