using App.Core.Text;

namespace App.Core.Visitor;

public class TextStatisticsVisitor : ITextVisitor
{
    public int HeadingsCount { get; private set; }
    public int ParagraphsCount { get; private set; }
    public int TotalWords { get; private set; }
    public int TotalCharacters { get; private set; }

    public void Visit(Heading heading)
    {
        HeadingsCount++;
        CountWordsAndCharacters(heading.Name);
    }

    public void Visit(Paragraph paragraph)
    {
        ParagraphsCount++;
        CountWordsAndCharacters(paragraph.Content);
    }

    private void CountWordsAndCharacters(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        TotalCharacters += text.Length;
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        TotalWords += words.Length;
    }

    public void Reset()
    {
        HeadingsCount = 0;
        ParagraphsCount = 0;
        TotalWords = 0;
        TotalCharacters = 0;
    }
}
