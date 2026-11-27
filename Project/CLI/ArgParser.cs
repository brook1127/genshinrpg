using System.Text;

namespace App.CLI;

public class ArgParser
{
    public Args Parse(string rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return new Args(string.Empty, string.Empty, [], new Dictionary<string, string>(), new HashSet<string>());
        }

        var tokens = Tokenize(rawInput);
        if (tokens.Count == 0)
        {
            return new Args(rawInput, string.Empty, [], new Dictionary<string, string>(), new HashSet<string>());
        }

        var commandName = tokens[0].ToLowerInvariant();
        var positional = new List<string>();
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        int i = 1;
        while (i < tokens.Count)
        {
            var token = tokens[i];
            if (token.StartsWith("--") && token.Length > 2)
            {
                var optName = token[2..];

                var eqIdx = optName.IndexOf('=');
                if (eqIdx != -1)
                {
                    var k = optName[..eqIdx];
                    var v = optName[(eqIdx + 1)..];
                    options[k] = v;
                    i++;
                    continue;
                }

                if (i + 1 < tokens.Count && !tokens[i + 1].StartsWith('-'))
                {
                    options[optName] = tokens[i + 1];
                    i += 2;
                }
                else
                {

                    flags.Add(optName);
                    i++;
                }
            }
            else if (token.StartsWith('-') && token.Length > 1 && !double.TryParse(token, out _))
            {
                var optName = token[1..];
                if (i + 1 < tokens.Count && !tokens[i + 1].StartsWith('-'))
                {
                    options[optName] = tokens[i + 1];
                    i += 2;
                }
                else
                {
                    flags.Add(optName);
                    i++;
                }
            }
            else
            {
                positional.Add(token);
                i++;
            }
        }

        return new Args(rawInput, commandName, positional, options, flags);
    }

    public Args parse(string rawInput) => Parse(rawInput);

    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        char quoteChar = '\0';

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];

            if ((c == '"' || c == '\'') && !inQuotes)
            {
                inQuotes = true;
                quoteChar = c;
            }
            else if (inQuotes && c == quoteChar)
            {
                inQuotes = false;
                quoteChar = '\0';
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (sb.Length > 0)
                {
                    tokens.Add(sb.ToString());
                    sb.Clear();
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        if (sb.Length > 0)
        {
            tokens.Add(sb.ToString());
        }

        return tokens;
    }
}
