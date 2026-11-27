using App.Core.Characters;
using Tests.Mocks;
using Xunit;

namespace Tests.Patterns;

public class MediatorPatternTests
{
    [Fact]
    public void Game_RegisterCharacter_ShouldAssignMediatorToCharacter()
    {

        var mockDisplayer = new DisplayerMock();
        var game = new Game(mockDisplayer);
        var character = new Character("Самурай", 110, 28);

        game.RegisterCharacter(character);

        Assert.Same(game, character.Mediator);
        Assert.Contains(character, game.Characters);
    }

    [Fact]
    public void CharacterAttack_ThroughMediator_ShouldCalculateDamageAndNotifyDisplayer()
    {

        var mockDisplayer = new DisplayerMock();
        var game = new Game(mockDisplayer);

        var attacker = game.CreateCharacter("Ассасін", 90, 40, 0.05);
        var defender = game.CreateCharacter("Танк", 150, 10, 0.25);
        mockDisplayer.Reset();

        attacker.Attack(defender);

        Assert.Equal(120, defender.Health);

        Assert.Contains(mockDisplayer.Lines, l =>
            l.Contains("[Посередник] Бій: Ассасін атакує Танк") &&
            l.Contains("Шкода: 30.0"));
    }

    [Fact]
    public void CharacterSpeak_ThroughMediator_ShouldBroadcastMessage()
    {

        var mockDisplayer = new DisplayerMock();
        var game = new Game(mockDisplayer);
        var character = game.CreateCharacter("Командир", 100, 20, 0.1);
        mockDisplayer.Reset();

        character.Speak("Усім зайняти оборонні позиції!");

        Assert.Contains(mockDisplayer.Lines, l =>
            l.Contains("[Посередник] Командир транслює повідомлення: \"Усім зайняти оборонні позиції!\""));
    }
}
