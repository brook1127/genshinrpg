using App.Core.Text;
using Tests.Mocks;
using Xunit;

namespace Tests.Core.Text;

public class TextHierarchyTests
{
    [Fact]
    public void Paragraph_Render_ShouldReturnContent()
    {

        const string text = "Це тестовий параграф документа.";
        var paragraph = new Paragraph(text);

        var rendered = paragraph.Render();

        Assert.Equal(text, rendered);
    }

    [Fact]
    public void Heading_Render_ShouldIncludeRankTabsAndChildren()
    {

        var root = new Heading("Розділ 1", 1);
        var subHeading = new Heading("Підрозділ 1.1", 2, root);
        var paragraph = new Paragraph("Текст підрозділу.");

        subHeading.Add(paragraph);
        root.Add(subHeading);

        var rendered = root.Render();

        Assert.Contains("\t§ Розділ 1", rendered);
        Assert.Contains("\t\t§ Підрозділ 1.1", rendered);
        Assert.Contains("\t\t\tТекст підрозділу.", rendered);
    }

    [Fact]
    public void TextDocument_Print_ShouldOutputHeaderRootAndFooter()
    {

        var mockDisplayer = new DisplayerMock();
        var doc = new TextDocument("Головний документ", mockDisplayer);
        doc.Root.Add(new Paragraph("Вміст"));

        doc.Print();

        Assert.Equal(2, mockDisplayer.DisplayLineCount);
        Assert.Equal("--- Структура та зміст документа ---", mockDisplayer.Lines[0]);
        Assert.Equal("------------------------------------", mockDisplayer.Lines[1]);

        Assert.Equal(1, mockDisplayer.DisplayCount);
        Assert.Same(doc.Root, mockDisplayer.Displayables[0]);
    }
}
