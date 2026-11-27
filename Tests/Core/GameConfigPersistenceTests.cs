using App.Core.Characters;
using App.Core.Combat;
using App.Core.Persistence;
using App.Core.Strategy;
using App.Infra.Data;

namespace Tests.Core.Persistence;

public class GameConfigPersistenceTests : IDisposable
{
    private readonly string _tempRepoPath = Path.Combine(Path.GetTempPath(), $"prac14_repo_{Guid.NewGuid()}.json");

    public void Dispose()
    {
        if (File.Exists(_tempRepoPath))
            File.Delete(_tempRepoPath);
    }

    [Fact]
    public void InMemoryRepositoryStub_SavesAndLoadsGameStateWithTurns()
    {
        var stubRepo = new InMemoryGameStateRepository();
        var game = new Game();
        var hero = game.CreateCharacter("Герой", 120, 30, 0.1, armor: 5, speed: 150, notifyDisplayer: false);
        var boss = game.CreateCharacter("Бос", 200, 25, 0.15, armor: 8, speed: 100, notifyDisplayer: false);

        var cfg = game.SetupGame([hero, boss], configName: "SaveStub", player: hero, opponent: boss);
        game.StartGame(cfg);
        game.BeginNextTurn([hero, boss]);
        game.ExecuteTurnAction(ActionId.Attack, hero, boss);

        game.SaveGameState(stubRepo, "SaveStub");

        var loadedGame = new Game();
        Assert.True(loadedGame.LoadGameState(stubRepo, "SaveStub"));
        Assert.Equal(2, loadedGame.Characters.Count);
        Assert.Single(loadedGame.Turns);
        Assert.Single(loadedGame.GetBattleHistory());
    }

    [Fact]
    public void JsonRepositoryManager_PersistsAndRestoresFullGameConfigTurnHistoryAndStats()
    {
        var repoManager = new JsonRepositoryManager(_tempRepoPath);
        var game = new Game();
        var hero = game.CreateCharacter(
            "Артур",
            100,
            20,
            0.1,
            items: [new Item("Меч світла", hpMod: 20, powerMod: 5, armorMod: 3, speedMod: 10)],
            notifyDisplayer: false,
            armor: 4,
            speed: 140);
        hero.SetAttackStrategy(new MagicAttackStrategy(0.15));
        hero.ApplyEffect(new StatusEffect("Щит віри", EffectKind.Buff, 3, armorMod: 5));

        var enemy = game.CreateCharacter("Троль", 180, 25, 0.05, notifyDisplayer: false, armor: 6, speed: 90);

        var cfg = game.SetupGame([hero, enemy], configName: "MidBattle", player: hero, opponent: enemy);
        game.StartGame(cfg);
        game.BeginNextTurn([hero, enemy]);
        game.ExecuteTurnAction(ActionId.MagicAttack, hero, enemy);

        var hpHeroBefore = hero.Health;
        var hpEnemyBefore = enemy.Health;

        game.SaveGameState(repoManager, "MidBattle");

        var restoredGame = new Game();
        var loadedOk = restoredGame.LoadGameState(repoManager, "MidBattle");

        Assert.True(loadedOk);
        Assert.Equal(2, restoredGame.Characters.Count);

        var restoredHero = restoredGame.FindCharacter("Артур")!;
        var restoredEnemy = restoredGame.FindCharacter("Троль")!;

        Assert.Equal(hpHeroBefore, restoredHero.Health, precision: 2);
        Assert.Equal(120, restoredHero.MaxHealth, precision: 2);
        Assert.Equal(25, restoredHero.Power, precision: 2);
        Assert.Equal(12, restoredHero.Armor, precision: 2);
        Assert.Equal(150, restoredHero.Speed, precision: 2);
        Assert.IsType<MagicAttackStrategy>(restoredHero.AttackStrategy);
        Assert.Single(restoredHero.ActiveEffects);

        Assert.Equal(hpEnemyBefore, restoredEnemy.Health, precision: 2);
        Assert.Single(restoredGame.Turns);
        Assert.Single(restoredGame.GetBattleHistory());
    }
}
