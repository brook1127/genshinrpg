using App.Core.Characters;
using App.Core.Observer;
using Tests.Mocks;
using Xunit;

namespace Tests.Patterns;

public class ObserverPatternTests
{
    [Fact]
    public void CharacterLogObserver_ShouldTrackEvents()
    {

        var character = new Character("Герой", 100, 20);
        var logObserver = new CharacterLogObserver();
        character.AttachObserver(logObserver);

        character.AddItem(new Item("Зілля сили", hpMod: 10, powerMod: 5));

        character.AddAbility(new Ability("Вогняний спалах", 30));

        character.TakeDamage(25);

        Assert.Contains(logObserver.Events, e => e.Contains("[ПРЕДМЕТ] Герой екіпірував 'Зілля сили'"));
        Assert.Contains(logObserver.Events, e => e.Contains("[ЗДОРОВ'Я] Герой: 100.0 -> 110.0"));
        Assert.Contains(logObserver.Events, e => e.Contains("[ЗДІБНІСТЬ] Герой здобув здібність 'Вогняний спалах'"));
        Assert.Contains(logObserver.Events, e => e.Contains("[ШКОДА] Герой отримав 25.0 шкоди. Залишок HP: 85.0"));
    }

    [Fact]
    public void Character_WhenHealthReachesZero_ShouldNotifyObserversAboutDeath()
    {

        var character = new Character("Гоблін", 40, 10);
        var logObserver = new CharacterLogObserver();
        character.AttachObserver(logObserver);

        character.TakeDamage(50);

        Assert.Equal(0, character.Health);
        Assert.Contains(logObserver.Events, e => e.Contains("[СМЕРТЬ] Персонаж Гоблін загинув у бою!"));
    }

    [Fact]
    public void DetachObserver_ShouldStopReceivingNotifications()
    {

        var character = new Character("Тестер", 100, 10);
        var logObserver = new CharacterLogObserver();
        character.AttachObserver(logObserver);

        character.TakeDamage(10);
        var countBefore = logObserver.Events.Count;

        character.DetachObserver(logObserver);
        character.TakeDamage(20);

        Assert.Equal(countBefore, logObserver.Events.Count);
    }

    [Fact]
    public void DisplayerCharacterObserver_ShouldOutputToDisplayer()
    {

        var mockDisplayer = new DisplayerMock();
        var observer = new DisplayerCharacterObserver(mockDisplayer);
        var character = new Character("Вартовий", 100, 20);
        character.AttachObserver(observer);

        character.TakeDamage(15);

        Assert.Contains(mockDisplayer.Lines, l =>
            l.Contains("[Спостереження] Вартовий отримав 15.0 шкоди (залишок HP: 85.0)"));
    }
}
