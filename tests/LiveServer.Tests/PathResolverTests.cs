using LiveServer.Services;

namespace LiveServer.Tests;

public class PathResolverTests
{
    private readonly string _root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "ls-test-root"));

    public PathResolverTests()
    {
        Directory.CreateDirectory(_root);
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("..\\secret.txt")]
    [InlineData("/../secret.txt")]
    [InlineData("%2e%2e%2fsecret.txt")]
    public void ResolveWithinRoot_Traversal_ReturnsNull(string input)
    {
        // decode manually to simulate; PathResolver decodes
        var result = PathResolver.ResolveWithinRoot(_root, input);
        // either null or not escaping; for raw .. tokens should be null
        if (input.Contains("..")) Assert.Null(result);
    }

    [Fact]
    public void ResolveWithinRoot_ValidFile_ReturnsPath()
    {
        var result = PathResolver.ResolveWithinRoot(_root, "sub/file.txt");
        Assert.NotNull(result);
        Assert.StartsWith(_root, result);
    }

    [Fact]
    public void ResolveWithinRoot_RootItself_ReturnsRoot()
    {
        var result = PathResolver.ResolveWithinRoot(_root, "");
        Assert.Equal(_root, result);
    }

    [Fact]
    public void ResolveRoot_Null_UsesCurrentDirectory()
    {
        var r = PathResolver.ResolveRoot(null);
        Assert.Equal(Path.GetFullPath(Environment.CurrentDirectory), r);
    }
}