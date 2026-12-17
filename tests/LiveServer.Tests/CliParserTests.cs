using LiveServer.Cli;

namespace LiveServer.Tests;

public class CliParserTests
{
    [Fact]
    public void Parse_Defaults()
    {
        var opts = CliParser.Parse(Array.Empty<string>(), out var help, out var ver, out var err);
        Assert.False(help);
        Assert.False(ver);
        Assert.Null(err);
        Assert.Equal(8080, opts.Port);
        Assert.Equal("localhost", opts.Host);
        Assert.Equal("static", opts.Mode);
    }

    [Fact]
    public void Parse_InvalidPort_Error()
    {
        CliParser.Parse(new[] { "--port", "70000" }, out _, out _, out var err);
        Assert.NotNull(err);
    }

    [Fact]
    public void Parse_InvalidMode_Error()
    {
        CliParser.Parse(new[] { "--mode", "foo" }, out _, out _, out var err);
        Assert.NotNull(err);
    }

    [Fact]
    public void Parse_ConflictingRoot_Error()
    {
        CliParser.Parse(new[] { "./dist", "--root", "./public" }, out _, out _, out var err);
        Assert.NotNull(err);
    }

    [Fact]
    public void Parse_WatchInFileMode_Error()
    {
        CliParser.Parse(new[] { "--mode", "files", "--watch" }, out _, out _, out var err);
        Assert.NotNull(err);
    }

    [Fact]
    public void Parse_ModeFileAlias_NormalizesToFiles()
    {
        var opts = CliParser.Parse(new[] { "--mode", "file" }, out _, out _, out var err);
        Assert.Null(err);
        Assert.Equal("files", opts.Mode);
    }

    [Fact]
    public void Parse_Help_Flag()
    {
        CliParser.Parse(new[] { "--help" }, out var help, out _, out _);
        Assert.True(help);
    }

    [Fact]
    public void Parse_Version_Flag()
    {
        CliParser.Parse(new[] { "--version" }, out _, out var ver, out _);
        Assert.True(ver);
    }
}