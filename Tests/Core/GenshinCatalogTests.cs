using App.Core.Catalog;
using App.Core.Characters;
using App.Infra.Api;

namespace Tests.Core.Catalog;

public class GenshinCatalogTests
{
    private readonly GenshinCharacterJsonParser _parser = new();
    private readonly StubGenshinCatalogProvider _provider = new();

    [Fact]
    public void ParseCharacterIds_ValidArray_ReturnsIds()
    {
        var ids = _parser.ParseCharacterIds("[\"diluc\", \"raiden\", \"zhongli\"]");

        Assert.Equal(3, ids.Count);
        Assert.Contains("diluc", ids);
        Assert.Contains("raiden", ids);
    }

    [Fact]
    public void ParseCharacterIds_InvalidJson_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => _parser.ParseCharacterIds("{not-an-array"));
    }

    [Fact]
    public void ParseCharacter_MissingName_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => _parser.ParseCharacter("{\"vision\":\"Pyro\"}"));
    }

    [Theory]
    [InlineData("diluc", "Diluc", "Pyro", "Claymore", 5)]
    [InlineData("raiden", "Raiden Shogun", "Electro", "Polearm", 5)]
    [InlineData("zhongli", "Zhongli", "Geo", "Polearm", 5)]
    [InlineData("barbara", "Barbara", "Hydro", "Catalyst", 4)]
    [InlineData("kaeya", "Kaeya", "Cryo", "Sword", 4)]
    public void StubProvider_ParsesAuthenticGenshinCharacters(
        string id,
        string expectedName,
        string expectedVision,
        string expectedWeapon,
        int expectedRarity)
    {
        var model = _provider.GetCharacter(id);

        Assert.NotNull(model);
        Assert.Equal(expectedName, model.Name);
        Assert.Equal(expectedVision, model.Element);
        Assert.Equal(expectedWeapon, model.WeaponType);
        Assert.Equal(expectedRarity, model.Rarity);
        Assert.NotEmpty(model.SkillTalents);
        Assert.NotEmpty(model.PassiveTalents);
        Assert.Equal(6, model.Constellations.Count);
        Assert.Contains($"https://genshin.jmp.blue/characters/{id}/portrait", model.PortraitUrl);
    }

    [Fact]
    public void Diluc_ParsesAscensionNumericStatsAndViewModelPayload()
    {
        var diluc = _provider.GetCharacter("diluc")!;

        Assert.Equal(12068.17, diluc.Stats.BaseHp, precision: 2);
        Assert.Equal(311.31, diluc.Stats.BaseAtk, precision: 2);
        Assert.Equal(728.82, diluc.Stats.BaseDef, precision: 2);
        Assert.Equal(0.192, diluc.Stats.CritRate, precision: 4);

        var vm = diluc.ToViewModelPayload();
        Assert.Equal("Diluc", vm["name"]);
        Assert.Equal("Pyro", vm["element"]);
        Assert.Equal("★★★★★", vm["rarityStars"]);
    }

    [Fact]
    public void ToCharacterProfile_And_LoadIntoGame_CreatesPlayableCharacter()
    {
        var game = new Game();
        var loaded = game.LoadCharactersFromCatalog(_provider, "diluc", "barbara");

        Assert.Equal(2, loaded.Count);
        var diluc = game.FindCharacter("Diluc");
        var barbara = game.FindCharacter("Barbara");

        Assert.NotNull(diluc);
        Assert.NotNull(barbara);
        Assert.True(diluc.Health > 100);
        Assert.True(diluc.Armor > 0);
        Assert.NotEmpty(diluc.Items);
        Assert.Equal(3, diluc.Abilities.Count);
        Assert.Contains(barbara.Abilities, a => a.HealAmount > 0);
    }
}
