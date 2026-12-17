using LiveServer.Watch;

namespace LiveServer.Tests;

public class ReloadClassifierTests
{
    [Theory]
    [InlineData("index.html", "full")]
    [InlineData("app.js", "full")]
    [InlineData("styles.css", "css")]
    [InlineData("logo.png", "image")]
    [InlineData("font.woff2", "font")]
    public void Classify_ReturnsExpected(string file, string expected)
    {
        Assert.Equal(expected, ReloadClassifier.Classify(file));
    }
}