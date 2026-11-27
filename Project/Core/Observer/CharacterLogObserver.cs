using App.Core.Characters;

namespace App.Core.Observer;

public class CharacterLogObserver : ICharacterObserver
{
    private readonly List<string> _events = [];

    public IReadOnlyList<string> Events => _events;

    public void OnDamageTaken(Character character, double damage, double remainingHealth)
    {
        _events.Add($"[ШКОДА] {character.Name} отримав {damage:F1} шкоди. Залишок HP: {remainingHealth:F1}");
    }

    public void OnHealthChanged(Character character, double oldHealth, double newHealth)
    {
        _events.Add($"[ЗДОРОВ'Я] {character.Name}: {oldHealth:F1} -> {newHealth:F1}");
    }

    public void OnItemAdded(Character character, Item item)
    {
        _events.Add($"[ПРЕДМЕТ] {character.Name} екіпірував '{item.Name}' (HP: +{item.HpMod}, Атака: +{item.PowerMod})");
    }

    public void OnAbilityAdded(Character character, Ability ability)
    {
        _events.Add($"[ЗДІБНІСТЬ] {character.Name} здобув здібність '{ability.Name}' (Сила: {ability.Power})");
    }

    public void OnDied(Character character)
    {
        _events.Add($"[СМЕРТЬ] Персонаж {character.Name} загинув у бою!");
    }

    public void Clear() => _events.Clear();
}
