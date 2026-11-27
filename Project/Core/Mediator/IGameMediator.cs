using App.Core.Characters;

namespace App.Core.Mediator;

public interface IGameMediator
{
    void Attack(Character attacker, Character target);
    void Broadcast(Character sender, string message);
    void RegisterCharacter(Character character);
}
