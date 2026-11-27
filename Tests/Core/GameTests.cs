using App.Core.Characters;
using Tests.Mocks;
using Xunit;

namespace Tests.Core.Characters;

public class GameTests
{
    [Fact]
    public void CreateCharacter_ShouldAddCharacterToCollectionAndNotifyDisplayer()
    {

        var mockDisplayer = new DisplayerMock();
        var game = new Game(mockDisplayer);

        var created = game.CreateCharacter(
            name: "Артур",
            health: 120,
            power: 25,
            resistance: 0.1
        );

        Assert.Single(game.Characters);
        Assert.Same(created, game.Characters[0]);
        Assert.Equal("Артур", created.Name);

        Assert.Equal(1, mockDisplayer.DisplayLineCount);
        Assert.Contains("New character was created: Артур", mockDisplayer.Lines[0]);

        Assert.Equal(1, mockDisplayer.DisplayCount);
        Assert.IsType<CharacterDto>(mockDisplayer.Displayables[0]);
    }

    [Fact]
    public void CreateCharacter_WithAbilitiesAndItems_ShouldAssignThemToCharacter()
    {

        var fakeDisplayer = new DisplayerFake();
        var game = new Game(fakeDisplayer);
        var abilities = new List<Ability> { new("Блискавка", 40) };
        var items = new List<Item> { new("Шолом", 30, 5) };

        var character = game.CreateCharacter(
            name: "Ронін",
            health: 100,
            power: 20,
            resistance: 0.05,
            abilities: abilities,
            items: items
        );

        Assert.Single(character.Abilities);
        Assert.Equal("Блискавка", character.Abilities[0].Name);
        Assert.Single(character.Items);
        Assert.Equal("Шолом", character.Items[0].Name);
        Assert.Equal(130, character.Health);
        Assert.Equal(25, character.Power);
    }
}
