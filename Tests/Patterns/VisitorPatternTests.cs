using App.Core.Text;
using App.Core.Visitor;
using Xunit;

namespace Tests.Patterns;

public class VisitorPatternTests
{
    [Fact]
    public void TextStatisticsVisitor_ShouldCollectCorrectCounts()
    {

        var root = new Heading("Розділ Перший", 1);
        var sub = new Heading("Підрозділ 1.1", 2, root);
        root.Add(sub);

        sub.Add(new Paragraph("Це перший абзац документа."));
        sub.Add(new Paragraph("А це другий тестовий параграф."));

        var visitor = new TextStatisticsVisitor();

        root.Accept(visitor);

        Assert.Equal(2, visitor.HeadingsCount);
        Assert.Equal(2, visitor.ParagraphsCount);
        Assert.True(visitor.TotalWords > 0);
        Assert.True(visitor.TotalCharacters > 0);
    }

    [Fact]
    public void MarkdownExportVisitor_ShouldFormatAsMarkdownHierarchy()
    {

        var root = new Heading("Книга Подій", 0);
        var chapter = new Heading("Глава 1", 1, root);
        root.Add(chapter);
        chapter.Add(new Paragraph("Вступний текст до розділу."));

        var visitor = new MarkdownExportVisitor();

        root.Accept(visitor);
        var markdown = visitor.GetMarkdown();

        Assert.Contains("# Книга Подій", markdown);
        Assert.Contains("## Глава 1", markdown);
        Assert.Contains("Вступний текст до розділу.", markdown);
    }
}
