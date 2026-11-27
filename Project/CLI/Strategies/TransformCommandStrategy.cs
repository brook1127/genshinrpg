using App.CLI.Dialog;
using App.CLI.Graphics;
using App.CLI.Rendering;
using App.Core.Catalog;
using App.Core.Characters;
using App.Core.Combat;
using App.Core.Strategy;
using App.Infra.Api;
using App.Infra.Display;

namespace App.CLI.Strategies;

public class TransformCommandStrategy(
    Game game,
    IDisplayer displayer,
    CharacterDialog? dialog = null,
    ICharacterCatalogProvider? catalogProvider = null,
    IPortraitCacheService? portraitCache = null) : ICommandStrategy
{
    private readonly Game _game = game;
    private readonly IDisplayer _displayer = displayer;
    private readonly CharacterDialog _dialog = dialog ?? new CharacterDialog();
    private readonly CharacterRenderer _charRenderer = new(portraitCache);
    private readonly ICharacterCatalogProvider _catalogProvider = catalogProvider ?? new StubGenshinCatalogProvider();
    private readonly IPortraitCacheService? _portraitCache = portraitCache;
    private readonly GenshinCharacterJsonParser _jsonParser = new();

    private static readonly HashSet<string> Selectors = new(StringComparer.OrdinalIgnoreCase)
    {
        "create", "create-char", "new-char",
        "import-char", "load-char",
        "set-strategy", "strat",
        "equip", "add-item",
        "learn", "add-ability",
        "heal"
    };

    public IReadOnlyCollection<string> GetCommandSelectors() => Selectors;

    public bool CanHandle(string commandName) => Selectors.Contains(commandName);

    public CommandResult ExecCommand(string commandName, Args args)
    {
        var cmd = commandName.ToLowerInvariant();
        switch (cmd)
        {
            case "create":
            case "create-char":
            case "new-char":
                return CreateCharacter(args);

            case "import-char":
            case "load-char":
                return ImportCharacter(args);

            case "set-strategy":
            case "strat":
                return SetStrategy(args);

            case "equip":
            case "add-item":
                return EquipItem(args);

            case "learn":
            case "add-ability":
                return LearnAbility(args);

            case "heal":
                return HealCharacter(args);

            default:
                return CommandResult.Fail($"Невідома команда трансформаційної стратегії: {cmd}");
        }
    }

    private CommandResult ImportCharacter(Args args)
    {
        var filePath = args.GetOption("file");
        var rawJson = args.GetOption("json");
        var id = args.GetPositional(0) ?? args.GetOption("id");

        CatalogCharacterModel? model = null;

        if (!string.IsNullOrWhiteSpace(filePath))
        {
            if (!File.Exists(filePath))
            {
                var err = $"JSON-файл '{filePath}' не знайдено.";
                _displayer.Display(CLIGraphic.FormatError(err));
                return CommandResult.Fail(err);
            }
            var fileJson = File.ReadAllText(filePath);
            model = _jsonParser.ParseCharacter(fileJson, id);
        }
        else if (!string.IsNullOrWhiteSpace(rawJson))
        {
            model = _jsonParser.ParseCharacter(rawJson, id);
        }
        else if (!string.IsNullOrWhiteSpace(id))
        {
            model = _catalogProvider.GetCharacter(id);
            if (model == null)
            {
                var err = $"Персонажа '{id}' не знайдено в каталозі. Доступні: {string.Join(", ", _catalogProvider.GetAvailableIds())}";
                _displayer.Display(CLIGraphic.FormatError(err));
                return CommandResult.Fail(err);
            }
        }
        else
        {
            var warn = "Використання: import-char <id> або import-char --file <path.json>";
            _displayer.Display(CLIGraphic.FormatWarning(warn));
            return CommandResult.Fail(warn);
        }

        var character = _game.ImportCatalogCharacter(model, notifyDisplayer: false);
        if (_portraitCache != null && !string.IsNullOrWhiteSpace(model.PortraitUrl))
        {
            var cached = _portraitCache.GetOrDownloadPortrait(model.Id, model.PortraitUrl, "portrait");
            if (cached.Success)
            {
                character.LocalGraphicPath = cached.LocalFilePath;
            }
        }
        _displayer.Display(_charRenderer.Transform(character));
        var msg = $"Персонажа '{character.Name}' імпортовано в гру.";
        _displayer.Display(CLIGraphic.FormatSuccess(msg));
        return CommandResult.Ok(msg, character);
    }

    private CommandResult CreateCharacter(Args args)
    {
        if (args.HasFlag("dialog") || !args.Options.ContainsKey("name") && args.Positional.Count == 0)
        {
            var createdViaDialog = _dialog.Run(_game);
            return createdViaDialog != null
                ? CommandResult.Ok($"Персонажа '{createdViaDialog.Name}' створено через інтерактивний діалог.", createdViaDialog)
                : CommandResult.Fail("Створення персонажа скасовано або завершилося помилкою.");
        }

        var name = args.GetOption("name") ?? args.GetPositional(0);
        if (string.IsNullOrWhiteSpace(name))
        {
            var msg = "Вкажіть ім'я персонажа через параметр --name <ім'я> або запустіть діалог 'create'.";
            _displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        var hp = args.GetOption<double>("hp", 100);
        var power = args.GetOption<double>("power", 20);
        var resist = args.GetOption<double>("resist", 0.10);
        var armor = args.GetOption<double>("armor", 0);
        var speed = args.GetOption<double>("speed", 100);
        var graphic = args.GetOption("graphic");
        var abilityName = args.GetOption("ability");
        var itemName = args.GetOption("item");

        var abilities = !string.IsNullOrWhiteSpace(abilityName)
            ? new List<Ability> { new(abilityName, 25) }
            : new List<Ability> { new("Базовий удар", 20) };

        var items = !string.IsNullOrWhiteSpace(itemName)
            ? new List<Item> { new(itemName, 15, 3) }
            : new List<Item>();

        var character = _game.CreateCharacter(
            name,
            hp,
            power,
            resist,
            abilities: abilities,
            items: items,
            graphicUrl: graphic,
            armor: armor,
            speed: speed
        );

        if (_portraitCache != null && !string.IsNullOrWhiteSpace(graphic))
        {
            var cached = _portraitCache.GetOrDownloadPortrait(character.Name, graphic, "portrait");
            if (cached.Success)
            {
                character.LocalGraphicPath = cached.LocalFilePath;
            }
        }

        _displayer.Display(_charRenderer.Transform(character));
        return CommandResult.Ok($"Персонажа '{name}' створено.", character);
    }

    private CommandResult SetStrategy(Args args)
    {
        var targetName = args.GetPositional(0) ?? args.GetOption("char");
        var stratType = args.GetPositional(1) ?? args.GetOption("type");

        if (string.IsNullOrWhiteSpace(targetName) || string.IsNullOrWhiteSpace(stratType))
        {
            var msg = "Формат: set-strategy <ім'я_персонажа> <standard | critical | piercing | magic>";
            _displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var character = _game.FindCharacter(targetName);
        if (character == null)
        {
            var msg = $"Персонажа '{targetName}' не знайдено.";
            _displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        IAttackStrategy newStrategy = stratType.ToLowerInvariant() switch
        {
            "critical" or "crit" => new CriticalAttackStrategy(2.0),
            "piercing" or "armor-piercing" => new ArmorPiercingAttackStrategy(),
            "magic" => new MagicAttackStrategy(0.1),
            _ => new StandardAttackStrategy()
        };

        character.SetAttackStrategy(newStrategy);
        var msgSuccess = $"Для '{character.Name}' встановлено стратегію атаки: {newStrategy.GetType().Name}.";
        _displayer.Display(CLIGraphic.FormatSuccess(msgSuccess));
        return CommandResult.Ok(msgSuccess, newStrategy);
    }

    private CommandResult EquipItem(Args args)
    {
        var targetName = args.GetPositional(0) ?? args.GetOption("char");
        var itemName = args.GetOption("item") ?? args.GetPositional(1) ?? "Амулет могутності";
        var hpMod = args.GetOption<double>("hp", 15);
        var powMod = args.GetOption<double>("power", 5);
        var armorMod = args.GetOption<double>("armor", 0);
        var speedMod = args.GetOption<double>("speed", 0);
        var flatBonus = args.GetOption<double>("flat", 0);
        var profBonus = args.GetOption<double>("prof", 0);

        if (string.IsNullOrWhiteSpace(targetName))
        {
            var msg = "Формат: equip <персонаж> --item <назва> --hp <бонус> --power <бонус> [--armor 2 --speed 10]";
            _displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var character = _game.FindCharacter(targetName);
        if (character == null)
        {
            var msg = $"Персонажа '{targetName}' не знайдено.";
            _displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        var item = new Item(itemName, hpMod, powMod, armorMod, speedMod, flatBonus, profBonus);
        character.AddItem(item);
        var okMsg = $"Предмет '{itemName}' (+{hpMod} HP, +{powMod} Pow, +{armorMod} Armor, +{speedMod} Spd) додано до '{character.Name}'.";
        _displayer.Display(CLIGraphic.FormatSuccess(okMsg));
        return CommandResult.Ok(okMsg, item);
    }

    private CommandResult LearnAbility(Args args)
    {
        var targetName = args.GetPositional(0) ?? args.GetOption("char");
        var skillName = args.GetOption("skill") ?? args.GetOption("ability") ?? args.GetPositional(1) ?? "Вогняний спалах";
        var power = args.GetOption<double>("power", 30);
        var typeArg = args.GetOption("type", "physical");
        var flatBonus = args.GetOption<double>("flat", 0);
        var resPen = args.GetOption<double>("pen", 0);

        if (string.IsNullOrWhiteSpace(targetName))
        {
            var msg = "Формат: learn <персонаж> --skill <назва> --power <урон> [--type physical|magic]";
            _displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var character = _game.FindCharacter(targetName);
        if (character == null)
        {
            var msg = $"Персонажа '{targetName}' не знайдено.";
            _displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        var dmgType = string.Equals(typeArg, "magic", StringComparison.OrdinalIgnoreCase)
            ? DamageType.Magic
            : DamageType.Physical;

        var ability = new Ability(skillName, power, dmgType, flatBonus, resistancePenetration: resPen);
        character.AddAbility(ability);
        var okMsg = $"Здібність '{skillName}' ({dmgType}, сила: {power}) додано персонажу '{character.Name}'.";
        _displayer.Display(CLIGraphic.FormatSuccess(okMsg));
        return CommandResult.Ok(okMsg, ability);
    }

    private CommandResult HealCharacter(Args args)
    {
        var targetName = args.GetPositional(0) ?? args.GetOption("char");
        var amount = args.GetOption<double>("amount", 30);

        if (string.IsNullOrWhiteSpace(targetName))
        {
            var msg = "Формат: heal <персонаж> [кількість_HP]";
            _displayer.Display(CLIGraphic.FormatWarning(msg));
            return CommandResult.Fail(msg);
        }

        var character = _game.FindCharacter(targetName);
        if (character == null)
        {
            var msg = $"Персонажа '{targetName}' не знайдено.";
            _displayer.Display(CLIGraphic.FormatError(msg));
            return CommandResult.Fail(msg);
        }

        character.Heal(amount);
        var okMsg = $"Персонажа '{character.Name}' зцілено на {amount} HP. Поточне здоров'я: {character.Health:F0}/{character.MaxHealth:F0}";
        _displayer.Display(CLIGraphic.FormatSuccess(okMsg));
        return CommandResult.Ok(okMsg, character.Health);
    }
}
