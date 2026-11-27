using App.CLI;

namespace Tests.CLI;

public class ArgParserTests
{
    private readonly ArgParser _parser = new();

    [Fact]
    public void Parse_EmptyOrWhitespace_ReturnsEmptyArgs()
    {
        var args = _parser.Parse("   ");

        Assert.Equal(string.Empty, args.CommandName);
        Assert.Empty(args.Positional);
        Assert.Empty(args.Options);
        Assert.Empty(args.Flags);
    }

    [Fact]
    public void Parse_SimpleCommand_ReturnsCommandName()
    {
        var args = _parser.Parse("help");

        Assert.Equal("help", args.CommandName);
        Assert.Empty(args.Positional);
    }

    [Fact]
    public void Parse_CommandWithPositionalArgs_ReturnsList()
    {
        var args = _parser.Parse("attack \"Слідопит Орін\" \"Печерний Троль\"");

        Assert.Equal("attack", args.CommandName);
        Assert.Equal(2, args.Positional.Count);
        Assert.Equal("Слідопит Орін", args.Positional[0]);
        Assert.Equal("Печерний Троль", args.Positional[1]);
    }

    [Fact]
    public void Parse_CommandWithOptionsAndFlags_ParsesCorrectly()
    {
        var args = _parser.Parse("create --name \"Маг Алістер\" --hp 110 -p 32 --graphic \"assets/mage.png\" --dialog --verbose");

        Assert.Equal("create", args.CommandName);
        Assert.Equal("Маг Алістер", args.GetOption("name"));
        Assert.Equal(110.0, args.GetOption<double>("hp"));
        Assert.Equal(32.0, args.GetOption<double>("p"));
        Assert.Equal("assets/mage.png", args.GetOption("graphic"));
        Assert.True(args.HasFlag("dialog"));
        Assert.True(args.HasFlag("verbose"));
    }

    [Fact]
    public void Parse_OptionWithEqualsSign_ParsesCorrectly()
    {
        var args = _parser.Parse("export --format=markdown --file=doc.md");

        Assert.Equal("export", args.CommandName);
        Assert.Equal("markdown", args.GetOption("format"));
        Assert.Equal("doc.md", args.GetOption("file"));
    }

    [Fact]
    public void MethodName_parse_DirectCompatibility()
    {
        var args = _parser.parse("list --all");

        Assert.Equal("list", args.CommandName);
        Assert.True(args.HasFlag("all"));
    }
}
