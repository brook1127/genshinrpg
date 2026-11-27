using App.Core.Characters;

namespace App.Core.Observer;

public interface ICharacterObserver
{
    void OnDamageTaken(Character character, double damage, double remainingHealth);
    void OnHealthChanged(Character character, double oldHealth, double newHealth);
    void OnItemAdded(Character character, Item item);
    void OnAbilityAdded(Character character, Ability ability);
    void OnDied(Character character);
}
