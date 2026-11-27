using App.CLI.Graphics;
using App.CLI.Rendering;
using App.Core.Characters;
using App.Core.Combat;
using App.Core.Memento;
using App.Core.Persistence;
using App.Infra.Display;

namespace App.CLI.Strategies;

public class GameCommandStrategy : ICommandStrategy
{
    private readonly Game _game;
    private readonly Func<string> _read;
    private readonly Action<string> _write;
    private readonly IGameStateRepository? _repository;
    private readonly BattleRenderer _renderer = new();
    private readonly TurnHistoryRenderer _historyRenderer = new();

    private static readonly HashSet<string> Selectors = new(StringComparer.OrdinalIgnoreCase)
    {
        "play", "continue", "resume", "attack", "duel",
        "start-battle", "next-turn", "act"
    };

    public GameCommandStrategy(
        Game game,
        IDisplayer displayer,
        Func<string>? reader = null,
        Action<string>? writer = null,
        IGameStateRepository? repository = null)
    {
        _game = game;
        _read = reader ?? (() => Console.ReadLine() ?? "5");
        _write = writer ?? displayer.Display;
        _repository = repository;
    }

    public IReadOnlyCollection<string> GetCommandSelectors() => Selectors;

    public bool CanHandle(string commandName) => Selectors.Contains(commandName);

    public CommandResult ExecCommand(string commandName, Args args)
    {
        switch (commandName.ToLowerInvariant())
        {
            case "play": return Play();
            case "continue":
            case "resume": return ContinueBattle(args);
            case "attack": return Attack(args);
            case "duel": return Duel(args);
            case "start-battle": return StartBattle(args);
            case "next-turn": return NextTurn();
            case "act": return ActCommand(args);
            default: return CommandResult.Fail("Невідома команда");
        }
    }

    private CommandResult StartBattle(Args args)
    {
        var p1 = args.GetPositional(0) != null ? _game.FindCharacter(args.GetPositional(0)!) : _game.Characters.ElementAtOrDefault(0);
        var p2 = args.GetPositional(1) != null ? _game.FindCharacter(args.GetPositional(1)!) : _game.Characters.ElementAtOrDefault(1);

        if (p1 == null || p2 == null || p1 == p2)
        {
            var msg = "Використання: start-battle <перший> <другий>";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        _game.ClearTurns();
        var config = _game.SetupGame([p1, p2], player: p1, opponent: p2);
        _game.StartGame(config);
        var turn = _game.BeginNextTurn([p1, p2]);

        var queue = string.Join(" -> ", turn.ActionQueue.Select(c => $"{c.Name}(Швд:{c.Speed:F0})"));
        var msgOk = $"Покроковий бій розпочато: {p1.Name} vs {p2.Name}. Крок {turn.TurnNumber}. Черга дій: {queue}";
        _write(CLIGraphic.FormatSuccess(msgOk));
        return CommandResult.Ok(msgOk, turn);
    }

    private CommandResult NextTurn()
    {
        if (_game.CurrentConfig == null || _game.CurrentConfig.ParticipantNames.Count < 2)
        {
            var msg = "Спочатку запустіть бій командою 'start-battle <p1> <p2>'.";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var turn = _game.BeginNextTurn();
        foreach (var log in turn.StatusMessages)
            _write(log);

        var queue = string.Join(" -> ", turn.ActionQueue.Select(c => $"{c.Name}(AP:{c.ActionPoints:F0})"));
        var okMsg = $"Крок {turn.TurnNumber} розпочато. Порядок дій: {queue}";
        _write(okMsg);
        return CommandResult.Ok(okMsg, turn);
    }

    private CommandResult ActCommand(Args args)
    {
        var actorName = args.GetPositional(0);
        var actionArg = args.GetPositional(1);
        var targetName = args.GetPositional(2);

        if (string.IsNullOrWhiteSpace(actorName) || string.IsNullOrWhiteSpace(actionArg))
        {
            var msg = "Використання: act <хто> <attack|magic|ability|defend|heal> [кого] [--skill-index 0]";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var actor = _game.FindCharacter(actorName);
        if (actor == null)
        {
            var err = $"Персонажа '{actorName}' не знайдено.";
            _write(CLIGraphic.FormatError(err));
            return CommandResult.Fail(err);
        }

        var target = !string.IsNullOrWhiteSpace(targetName)
            ? _game.FindCharacter(targetName)
            : _game.Characters.FirstOrDefault(c => c != actor && c.IsAlive) ?? actor;

        if (target == null)
        {
            var err = $"Ціль '{targetName}' не знайдено.";
            _write(CLIGraphic.FormatError(err));
            return CommandResult.Fail(err);
        }

        var actionId = actionArg.ToLowerInvariant() switch
        {
            "magic" => ActionId.MagicAttack,
            "ability" or "skill" => ActionId.UseAbility,
            "defend" => ActionId.Defend,
            "heal" => ActionId.Heal,
            _ => ActionId.Attack
        };

        var skillIndex = args.GetOption<int>("skill-index", 0);
        var actionTarget = (actionId == ActionId.Heal || actionId == ActionId.Defend) && string.IsNullOrWhiteSpace(targetName)
            ? actor
            : target;

        var record = _game.ExecuteTurnAction(actionId, actor, actionTarget, skillIndex);
        _write($"[Крок {record.TurnNumber}] {record.Breakdown}");
        return CommandResult.Ok(record.Breakdown, record);
    }

    private CommandResult Play()
    {
        if (_game.Characters.Count < 2)
        {
            var msg = "Потрібно щонайменше двоє персонажів.";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        if (_game.CanResumeBattle())
        {
            var (savedPlayer, savedEnemy) = _game.GetActiveBattleFighters();
            if (savedPlayer != null && savedEnemy != null)
            {
                _write($"Знайдено незавершений бій: {savedPlayer.Name} (HP:{savedPlayer.Health:F0}/{savedPlayer.MaxHealth:F0}) vs {savedEnemy.Name} (HP:{savedEnemy.Health:F0}/{savedEnemy.MaxHealth:F0}), раунд {_game.Turns.Count}. Продовжити з останнього сейву? (y/n)");
                var answer = _read().Trim();
                if (string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(answer, "так", StringComparison.OrdinalIgnoreCase))
                {
                    return RunBattleLoop(savedPlayer, savedEnemy, isResume: true);
                }
            }
        }

        _write("Оберіть свого персонажа:");
        for (int i = 0; i < _game.Characters.Count; i++)
            _write($"  {i + 1}. {_game.Characters[i].Name} (HP:{_game.Characters[i].Health:F0}, Сила:{_game.Characters[i].Power:F0}, Броня:{_game.Characters[i].Armor:F0}, Швидк:{_game.Characters[i].Speed:F0})");
        var player = _game.FindCharacter(_read().Trim()) ?? _game.Characters[0];

        var enemies = _game.Characters.Where(c => c != player).ToList();
        _write("Оберіть суперника:");
        for (int i = 0; i < enemies.Count; i++)
            _write($"  {i + 1}. {enemies[i].Name} (HP:{enemies[i].Health:F0}, Сила:{enemies[i].Power:F0}, Броня:{enemies[i].Armor:F0}, Швидк:{enemies[i].Speed:F0})");
        var enemy = int.TryParse(_read().Trim(), out int idx) && idx >= 1 && idx <= enemies.Count
            ? enemies[idx - 1]
            : enemies[0];

        var playerSave = player.Save();
        var enemySave = enemy.Save();

        _game.ClearTurns();
        var config = _game.SetupGame([player, enemy], player: player, opponent: enemy);
        _game.StartGame(config);

        return RunBattleLoop(player, enemy, isResume: false, playerSave: playerSave, enemySave: enemySave);
    }

    private CommandResult ContinueBattle(Args args)
    {
        var saveName = args.GetPositional(0) ?? args.GetOption("save");
        if (!string.IsNullOrWhiteSpace(saveName))
        {
            if (_repository == null)
            {
                var err = "Сховище не підключене для завантаження сейву.";
                _write(CLIGraphic.FormatError(err));
                return CommandResult.Fail(err);
            }

            if (!_game.LoadGameState(_repository, saveName))
            {
                var err = $"Збереження '{saveName}' не знайдено.";
                _write(CLIGraphic.FormatError(err));
                return CommandResult.Fail(err);
            }
        }
        else if (!_game.CanResumeBattle() && _repository != null)
        {
            _game.LoadGameState(_repository, string.Empty);
        }

        if (!_game.CanResumeBattle())
        {
            var msg = "Немає активного незавершеного бою для продовження з останнього сейву. Запустіть бій командою 'play' або 'start-battle'.";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var (player, enemy) = _game.GetActiveBattleFighters();
        _write(CLIGraphic.FormatSuccess(
            $"Продовження бою з останнього сейву: {player!.Name} (HP:{player.Health:F0}/{player.MaxHealth:F0}) vs {enemy!.Name} (HP:{enemy.Health:F0}/{enemy.MaxHealth:F0}), раунд {_game.Turns.Count}."));

        return RunBattleLoop(player, enemy, isResume: true);
    }

    private CommandResult RunBattleLoop(
        Character player,
        Character enemy,
        bool isResume,
        CharacterMemento? playerSave = null,
        CharacterMemento? enemySave = null)
    {
        playerSave ??= player.Save();
        enemySave ??= enemy.Save();

        var lastActionRecord = isResume ? _game.GetBattleHistory().LastOrDefault() : null;
        string last = lastActionRecord != null ? $"[Сейв] {lastActionRecord.Breakdown}" : "";

        bool pendingResumeTurn = isResume;
        while (player.IsAlive && enemy.IsAlive)
        {
            Turn turn;
            int startActorIndex = 0;

            if (pendingResumeTurn && _game.CurrentTurn != null && !_game.CurrentTurn.IsCompleted)
            {
                turn = _game.CurrentTurn;
                if (turn.ActionQueue.Count == 0)
                {
                    turn.BeginTurn();
                }

                startActorIndex = Math.Clamp(turn.History.Count, 0, turn.ActionQueue.Count);
                if (startActorIndex >= turn.ActionQueue.Count)
                {
                    turn.CompleteTurn();
                    turn = _game.BeginNextTurn([player, enemy]);
                    startActorIndex = 0;
                }
            }
            else
            {
                turn = _game.BeginNextTurn([player, enemy]);
            }

            pendingResumeTurn = false;

            if (startActorIndex == 0)
            {
                foreach (var statusMsg in turn.StatusMessages)
                    _write(statusMsg);
            }

            if (!player.IsAlive || !enemy.IsAlive)
                break;

            var queueSummary = string.Join(" -> ", turn.ActionQueue.Select(c => c.Name));
            _write($"[Крок {turn.TurnNumber}] Черга дій за швидкістю: {queueSummary}");

            for (int i = startActorIndex; i < turn.ActionQueue.Count; i++)
            {
                var actor = turn.ActionQueue[i];
                if (!player.IsAlive || !enemy.IsAlive)
                    break;
                if (!actor.IsAlive)
                    continue;

                if (actor == player)
                {
                    bool acted = false;
                    while (!acted)
                    {
                        _write(_renderer.Transform(new BattleState(player, enemy, turn.TurnNumber, last)));
                        _write("1 - атака, 2 - здібність, 3 - захист, 4 - лікування, 5 - втекти, 6 - маг. атака, 7 - історія, 8 - зберегти, 9 - зберегти і вийти");
                        var rawChoice = _read().Trim();
                        var parts = rawChoice.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        var choice = parts.Length > 0 ? parts[0] : "1";
                        var subIdx = parts.Length > 1 && int.TryParse(parts[1], out var parsedIdx) ? Math.Max(0, parsedIdx - 1) : 0;

                        switch (choice)
                        {
                            case "7":
                                _write(_historyRenderer.Transform(_game.Turns));
                                continue;

                            case "8":
                                if (_repository != null)
                                {
                                    var saveName = $"BattleSave-T{turn.TurnNumber}";
                                    _game.SaveGameState(_repository, saveName);
                                    _write(CLIGraphic.FormatSuccess($"Стан гри збережено під іменем '{saveName}'."));
                                }
                                else
                                {
                                    _write(CLIGraphic.FormatWarning("Сховище не підключене для швидкого збереження."));
                                }
                                continue;

                            case "9":
                                if (_repository != null)
                                {
                                    const string pauseSaveName = "LastSave";
                                    _game.SaveGameState(_repository, pauseSaveName);
                                    var pausedMsg = $"Бій призупинено та збережено у '{pauseSaveName}'. Введіть 'continue' для продовження.";
                                    _write(CLIGraphic.FormatSuccess(pausedMsg));
                                    return CommandResult.Ok(pausedMsg, _game.CurrentConfig);
                                }
                                else
                                {
                                    _write(CLIGraphic.FormatWarning("Сховище не підключене для збереження бою."));
                                    return CommandResult.Ok("Бій призупинено.");
                                }

                            case "5":
                                _game.MarkBattleFinished();
                                if (_repository != null)
                                    _game.SaveGameState(_repository, "AutoSave");
                                _write($"{player.Name} втік з бою.");
                                return CommandResult.Ok("Гравець втік.");

                            case "2":
                            {
                                var rec = turn.Act(ActionId.UseAbility, player, enemy, subIdx);
                                last = rec.Breakdown;
                                acted = true;
                                break;
                            }

                            case "3":
                            {
                                var rec = turn.Act(ActionId.Defend, player, player);
                                last = rec.Breakdown;
                                acted = true;
                                break;
                            }

                            case "4":
                            {
                                var rec = turn.Act(ActionId.Heal, player, player);
                                last = rec.Breakdown;
                                acted = true;
                                break;
                            }

                            case "6":
                            {
                                var rec = turn.Act(ActionId.MagicAttack, player, enemy);
                                last = rec.Breakdown;
                                acted = true;
                                break;
                            }

                            default:
                            {
                                var rec = turn.Act(ActionId.Attack, player, enemy);
                                last = $"{player.Name} атакує: {rec.DamageDealt:F1} шкоди.";
                                acted = true;
                                break;
                            }
                        }
                    }

                    if (!enemy.IsAlive)
                    {
                        turn.CompleteTurn();
                        _game.MarkBattleFinished();
                        if (_repository != null)
                            _game.SaveGameState(_repository, "AutoSave");
                        _write(_renderer.Transform(new BattleState(player, enemy, turn.TurnNumber, last, $"Перемога: {player.Name}")));
                        return CommandResult.Ok($"Перемога {player.Name}", player);
                    }
                }
                else
                {
                    var enemyAction = enemy.Abilities.Count > 0 && turn.TurnNumber % 2 == 0
                        ? ActionId.UseAbility
                        : ActionId.Attack;
                    var rec = turn.Act(enemyAction, enemy, player);
                    last = $"{last} {enemy.Name} ({rec.ActionName}): {rec.DamageDealt:F1} шкоди.".Trim();

                    if (!player.IsAlive)
                    {
                        turn.CompleteTurn();
                        _game.MarkBattleFinished();
                        _write(_renderer.Transform(new BattleState(player, enemy, turn.TurnNumber, last, $"Поразка: {player.Name}")));
                        _write("Відновити стан персонажів до бою? (y/n)");
                        if (_read().Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
                        {
                            player.Restore(playerSave);
                            enemy.Restore(enemySave);
                            _game.ClearTurns();
                            _write("Стан відновлено.");
                        }
                        if (_repository != null)
                            _game.SaveGameState(_repository, "AutoSave");
                        return CommandResult.Ok("Поразка.", player);
                    }
                }
            }

            turn.CompleteTurn();
            if (_repository != null && player.IsAlive && enemy.IsAlive)
            {
                _game.SaveGameState(_repository, "AutoSave");
            }
        }

        _game.MarkBattleFinished();
        if (!enemy.IsAlive)
            return CommandResult.Ok($"Перемога {player.Name}", player);
        if (!player.IsAlive)
            return CommandResult.Ok("Поразка.", player);

        return CommandResult.Ok("Бій завершено.");
    }

    private CommandResult Attack(Args args)
    {
        var a = args.GetPositional(0);
        var b = args.GetPositional(1);
        if (a == null || b == null)
        {
            var msg = "Використання: attack <хто> <кого>";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var attacker = _game.FindCharacter(a);
        var target = _game.FindCharacter(b);
        if (attacker == null || target == null)
        {
            var msg = "Персонажа не знайдено.";
            _write(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        attacker.Attack(target);
        return CommandResult.Ok($"{target.Name}: {target.Health:F1}/{target.MaxHealth:F1} HP");
    }

    private CommandResult Duel(Args args)
    {
        var c1 = args.GetPositional(0) != null ? _game.FindCharacter(args.GetPositional(0)!) : _game.Characters.ElementAtOrDefault(0);
        var c2 = args.GetPositional(1) != null ? _game.FindCharacter(args.GetPositional(1)!) : _game.Characters.ElementAtOrDefault(1);

        if (c1 == null || c2 == null || c1 == c2)
        {
            var msg = "Використання: duel <перший> <другий>";
            _write(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        _game.ClearTurns();
        var config = _game.SetupGame([c1, c2], player: c1, opponent: c2);
        _game.StartGame(config);

        int round = 1;
        while (c1.IsAlive && c2.IsAlive && round <= 50)
        {
            var turn = _game.BeginNextTurn([c1, c2]);
            foreach (var actor in turn.ActionQueue)
            {
                if (!c1.IsAlive || !c2.IsAlive) break;
                if (!actor.IsAlive) continue;

                var target = actor == c1 ? c2 : c1;
                turn.Act(ActionId.Attack, actor, target);
            }
            turn.CompleteTurn();
            round = turn.TurnNumber;
            if (!c1.IsAlive || !c2.IsAlive) break;
            round++;
        }

        _game.MarkBattleFinished();
        var winner = c1.Health > 0 ? c1 : c2;
        var summary = $"Переміг {winner.Name} (раунд {_game.Turns.Count}, HP {winner.Health:F1})";
        _write(summary);
        return CommandResult.Ok(summary, winner);
    }
}
