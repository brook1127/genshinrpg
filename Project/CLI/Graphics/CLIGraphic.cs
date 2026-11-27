namespace App.CLI.Graphics;

public static class CLIGraphic
{
    public static string HpBar(double current, double max, int width = 20)
    {
        if (max <= 0) max = 1;
        var ratio = Math.Clamp(current, 0, max) / max;
        var filled = (int)Math.Round(ratio * width);
        return "[" + new string('#', filled) + new string('-', width - filled) + "]";
    }

    public static string FormatSuccess(string message) => message;
    public static string FormatInfo(string message) => message;
    public static string FormatWarning(string message) => "Увага: " + message;
    public static string FormatError(string message) => "Помилка: " + message;

    public static string GetGraphic(string name)
    {
        var lower = name.ToLowerInvariant();

        if (lower.Contains("жрец") || lower.Contains("жрець") || lower.Contains("форайс") || lower.Contains("priest") || lower.Contains("cleric"))
        {
            return
                "       /\\\n" +
                "      /  \\    _|_\n" +
                "     /____\\    |\n" +
                "     ( •.•)   /|\\\n" +
                "     <| + |>-=-*-\n" +
                "     /    \\    |\n" +
                "    /______\\";
        }

        if (lower.Contains("вор") || lower.Contains("злодій") || lower.Contains("розбій") || lower.Contains("ярнам") || lower.Contains("thief") || lower.Contains("rogue"))
        {
            return
                "       ,--.\n" +
                "      (o.o )  /|\n" +
                "      <|  |>-/ |\n" +
                "      /    \\ |/\n" +
                "     /______\\";
        }

        if (lower.Contains("лучник") || lower.Contains("лордран") || lower.Contains("слідопит") || lower.Contains("archer") || lower.Contains("ranger"))
        {
            return
                "       __\n" +
                "      /  \\   )\n" +
                "     (•_• ) //)\n" +
                "     <|  |>-=-»>\n" +
                "     /    \\ \\\\)\n" +
                "    /______\\ )";
        }

        if (lower.Contains("троль") || lower.Contains("бос") || lower.Contains("монстр") || lower.Contains("troll"))
        {
            return
                "     /\\  ___  /\\\n" +
                "    (  o  v  o  )\n" +
                "    /|  ===  |\\\n" +
                "   / |  vvv  | \\\n" +
                "     (__/ \\__)";
        }

        if (lower.Contains("маг") || lower.Contains("чародій") || lower.Contains("mage") || lower.Contains("wizard"))
        {
            return
                "       /\\\n" +
                "      /  \\   *\n" +
                "     /____\\  |\\\n" +
                "     (o.o)   | \\\n" +
                "     <|>===>-*-*\n" +
                "     /   \\   |";
        }

        if (lower.Contains("воїн") || lower.Contains("вартов") || lower.Contains("лицар") || lower.Contains("грім") || lower.Contains("warrior"))
        {
            return
                "      /| _________________\n" +
                " O|===|* >________________>\n" +
                "      \\|\n" +
                "      / \\\n" +
                "     [=====]";
        }

        return
            "       __\n" +
            "      (•_•)\n" +
            "      <|  |>\n" +
            "      /    \\\n" +
            "     /______\\";
    }
}
