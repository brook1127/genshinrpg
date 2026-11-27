using App.Core.Characters;
using App.Core.Combat;

namespace Tests.Core.Combat;

public class TurnBasedCombatTests
{
    [Fact]
    public void TurnBegin_Speed200_150_100_OrdersAndGrantsExtraActionCorrectly()
    {
        var slow = new Character("Повільний", 100, 20, 0, armor: 0, speed: 100);
        var mid = new Character("Середній", 100, 20, 0, armor: 0, speed: 150);
        var fast = new Character("Швидкий", 100, 20, 0, armor: 0, speed: 200);

        var turn = new Turn(1, [slow, mid, fast]);
        var queue = turn.BeginTurn();

        Assert.Equal(4, queue.Count);
        Assert.Same(fast, queue[0]);
        Assert.Same(mid, queue[1]);
        Assert.Same(slow, queue[2]);
        Assert.Same(fast, queue[3]);
    }

    [Fact]
    public void TurnBegin_Speed150_CarriesOverActionPointsForTurn2ExtraAction()
    {
        var slow = new Character("Воїн", 100, 20, 0, armor: 0, speed: 100);
        var rogue = new Character("Вор", 100, 20, 0, armor: 0, speed: 150);

        var turn1 = new Turn(1, [slow, rogue]);
        var q1 = turn1.BeginTurn();
        Assert.Equal([rogue, slow], q1);

        turn1.Act(ActionId.Attack, rogue, slow);
        turn1.Act(ActionId.Attack, slow, rogue);
        turn1.CompleteTurn();

        Assert.Equal(50, rogue.ActionPoints);
        Assert.Equal(0, slow.ActionPoints);

        var turn2 = new Turn(2, [slow, rogue]);
        var q2 = turn2.BeginTurn();
        Assert.Equal(3, q2.Count);
        Assert.Equal(2, q2.Count(c => c == rogue));
    }

    [Fact]
    public void TurnAct_And_StatusEffects_TickAndLogHistory()
    {
        var mage = new Character("Маг", 100, 25, 0.1, armor: 2, speed: 120);
        var enemy = new Character("Орк", 150, 20, 0.1, armor: 10, speed: 100);
        mage.AddAbility(new Ability(
            "Вогняне прокляття",
            power: 30,
            DamageType.Magic,
            appliedEffect: new StatusEffect("Горіння", EffectKind.Debuff, durationTurns: 2, damagePerTurn: 10)));

        var game = new Game();
        var config = game.SetupGame([mage, enemy]);
        game.StartGame(config);

        var t1 = game.BeginNextTurn([mage, enemy]);
        var rec = t1.Act(ActionId.UseAbility, mage, enemy, abilityIndex: 0);

        Assert.Equal(27, rec.DamageDealt, precision: 2);
        Assert.Equal(123, enemy.Health, precision: 2);
        Assert.Single(enemy.ActiveEffects);

        var t2 = game.BeginNextTurn([mage, enemy]);
        Assert.Equal(113, enemy.Health, precision: 2);
        Assert.Contains(t2.StatusMessages, m => m.Contains("Горіння"));
        Assert.Single(game.GetBattleHistory());
    }

    [Fact]
    public void Character_HealTarget_ActionInt_And_CheckStatus_WorkProperly()
    {
        var priest = new Character("Жрець", 120, 20, 0.15, armor: 5, speed: 110);
        var ally = new Character("Союзник", 100, 20, 0.1);
        ally.TakeDamage(40);

        priest.Heal(ally, 25);
        Assert.Equal(85, ally.Health);

        var defendRes = priest.Action((int)ActionId.Defend, priest);
        Assert.True(priest.IsDefending);
        Assert.Equal(ActionId.Defend, defendRes.ActionId);

        var status = priest.CheckStatus();
        Assert.True(status.IsAlive);
        Assert.Equal(10, status.Armor);
        Assert.Contains("У захисній стійці", status.ToString());
    }
}
