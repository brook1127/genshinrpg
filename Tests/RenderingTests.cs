using App.CLI.Graphics;
using App.CLI.Rendering;
using App.Core.Characters;

namespace Tests.CLI;

public class RenderingTests
{
    [Fact]
    public void HpBar_FillsHalf()
    {
        Assert.Equal("[#####-----]", CLIGraphic.HpBar(50, 100, 10));
    }

    [Fact]
    public void HpBar_ClampsOverMax()
    {
        Assert.Equal("[##########]", CLIGraphic.HpBar(500, 100, 10));
    }

    [Fact]
    public void CharacterRenderer_ContainsNameAndGraphicUrl()
    {
        var hero = new Character("Орін", 120, 25, 0.1, graphicUrl: "https://optima.ua/orin.png");

        var text = new CharacterRenderer().Transform(hero);

        Assert.Contains("Орін", text);
        Assert.Contains("https://optima.ua/orin.png", text);
        Assert.Contains("Консольна графіка", text);
    }

    [Fact]
    public void TableRenderer_ListsAllCharacters()
    {
        var text = new CharacterTableRenderer().Transform(new List<Character>
        {
            new("Орін", 100, 20),
            new("Грім", 130, 15)
        });

        Assert.Contains("Орін", text);
        Assert.Contains("Грім", text);
    }

    [Fact]
    public void TableRenderer_EmptyList_ShowsMessage()
    {
        var text = new CharacterTableRenderer().Transform(new List<Character>());

        Assert.Contains("немає", text);
    }

    [Fact]
    public void BattleRenderer_ShowsRoundAndBothNames()
    {
        var state = new BattleState(new Character("Герой", 100, 20), new Character("Бос", 200, 30), 3, "Герой вдарив");

        var text = new BattleRenderer().Transform(state);

        Assert.Contains("Раунд 3", text);
        Assert.Contains("Герой", text);
        Assert.Contains("Бос", text);
    }
}
