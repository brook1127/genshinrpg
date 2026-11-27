using System.Globalization;

namespace App.CLI;

public class Args
{
    public string RawInput { get; }
    public string CommandName { get; }
    public IReadOnlyList<string> Positional { get; }
    public IReadOnlyDictionary<string, string> Options { get; }
    public IReadOnlySet<string> Flags { get; }

    public Args(
        string rawInput,
        string commandName,
        IEnumerable<string> positional,
        IDictionary<string, string> options,
        ISet<string> flags)
    {
        RawInput = rawInput;
        CommandName = commandName;
        Positional = positional.ToList();
        Options = new Dictionary<string, string>(options, StringComparer.OrdinalIgnoreCase);
        Flags = new HashSet<string>(flags, StringComparer.OrdinalIgnoreCase);
    }

    public string? GetOption(string name, string? defaultValue = null)
    {
        return Options.TryGetValue(name, out var val) ? val : defaultValue;
    }

    public T? GetOption<T>(string name, T? defaultValue = default) where T : IParsable<T>
    {
        if (!Options.TryGetValue(name, out var val))
            return defaultValue;

        if (typeof(T) == typeof(double) || typeof(T) == typeof(float) || typeof(T) == typeof(decimal))
        {
            var normalized = val.Replace(',', '.');
            if (T.TryParse(normalized, CultureInfo.InvariantCulture, out var normalizedResult))
                return normalizedResult;
        }

        if (T.TryParse(val, CultureInfo.InvariantCulture, out var invariantResult))
            return invariantResult;

        if (T.TryParse(val, CultureInfo.CurrentCulture, out var localResult))
            return localResult;

        return defaultValue;
    }

    public bool HasFlag(string name)
    {
        return Flags.Contains(name);
    }

    public string? GetPositional(int index, string? defaultValue = null)
    {
        return index >= 0 && index < Positional.Count ? Positional[index] : defaultValue;
    }
}
