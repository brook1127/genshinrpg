using App.Core.Characters;
using App.Infra.Display;

namespace App.Core.Observer;

public class DisplayerCharacterObserver(IDisplayer displayer) : ICharacterObserver
{
    private readonly IDisplayer _displayer = displayer;

    public void OnDamageTaken(Character character, double damage, double remainingHealth)
    {
        _displayer.Display($"  [Спостереження] {character.Name} отримав {damage:F1} шкоди (залишок HP: {remainingHealth:F1})");
    }

    public void OnHealthChanged(Character character, double oldHealth, double newHealth)
    {
        _displayer.Display($"  [Спостереження] Здоров'я {character.Name} змінилося: {oldHealth:F1} -> {newHealth:F1}");
    }

    public void OnItemAdded(Character character, Item item)
    {
        _displayer.Display($"  [Спостереження] {character.Name} отримав предмет: {item.Name}");
    }

    public void OnAbilityAdded(Character character, Ability ability)
    {
        _displayer.Display($"  [Спостереження] {character.Name} вивчив здібність: {ability.Name}");
    }

    public void OnDied(Character character)
    {
        _displayer.Display($"  [Спостереження: СМЕРТЬ] Персонаж {character.Name} загинув!");
    }
}
