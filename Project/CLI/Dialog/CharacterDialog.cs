using System.Globalization;
using App.Core.Characters;

namespace App.CLI.Dialog;

public class CharacterDialog
{
    private readonly Func<string> _read;
    private readonly Action<string> _write;

    public CharacterDialog(Func<string>? reader = null, Action<string>? writer = null)
    {
        _read = reader ?? (() => Console.ReadLine() ?? string.Empty);
        _write = writer ?? Console.WriteLine;
    }

    public Character? Run(Game game)
    {
        _write("Ім'я:");
        var name = _read().Trim();
        if (name.Length == 0)
        {
            _write("Ім'я не може бути порожнім.");
            return null;
        }

        var hp = AskPositiveNumber("HP (за замовчуванням 100):", 100);
        var power = AskPositiveNumber("Сила (за замовчуванням 20):", 20);
        var armor = AskNonNegativeNumber("Броня (за замовчуванням 0):", 0);
        var speed = AskPositiveNumber("Швидкість (за замовчуванням 100):", 100);
        var resist = Math.Clamp(AskNonNegativeNumber("Опір від 0 до 0.5 (за замовчуванням 0.1):", 0.1), 0, 0.5);

        _write("Посилання на графіку (Enter - пропустити):");
        var url = _read().Trim();

        _write("Здібність (Enter - пропустити):");
        var ability = _read().Trim();

        _write("Предмет (Enter - пропустити):");
        var item = _read().Trim();

        var abilities = ability.Length > 0 ? new List<Ability> { new(ability, 25) } : null;
        var items = item.Length > 0 ? new List<Item> { new(item, 10, 2) } : null;

        return game.CreateCharacter(
            name,
            hp,
            power,
            resist,
            abilities,
            items,
            graphicUrl: url.Length > 0 ? url : null,
            armor: armor,
            speed: speed);
    }

    private double AskPositiveNumber(string question, double fallback)
    {
        _write(question);
        var raw = _read().Trim();
        return TryParseNumber(raw, out var v) && v > 0 ? v : fallback;
    }

    private double AskNonNegativeNumber(string question, double fallback)
    {
        _write(question);
        var raw = _read().Trim();
        return TryParseNumber(raw, out var v) && v >= 0 ? v : fallback;
    }

    private static bool TryParseNumber(string raw, out double value)
    {
        var normalized = raw.Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || double.TryParse(raw, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }
}
