using LiveServer.Services;

namespace LiveServer.Tests;

public class FileBrowserServiceTests
{
    [Fact]
    public void List_EmptyDirectory_ReturnsEmpty()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ls-empty-" + Guid.NewGuid());
        Directory.CreateDirectory(tmp);
        try
        {
            var svc = new FileBrowserService();
            var entries = svc.List(tmp, "");
            Assert.Empty(entries);
        }
        finally { Directory.Delete(tmp, true); }
    }

    [Fact]
    public void List_FilesAndDirs_ReturnsBoth()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ls-list-" + Guid.NewGuid());
        Directory.CreateDirectory(tmp);
        Directory.CreateDirectory(Path.Combine(tmp, "sub"));
        File.WriteAllText(Path.Combine(tmp, "a.txt"), "x");
        try
        {
            var svc = new FileBrowserService();
            var entries = svc.List(tmp, "");
            Assert.Equal(2, entries.Count);
            Assert.Contains(entries, e => e.IsDirectory && e.Name == "sub");
            Assert.Contains(entries, e => !e.IsDirectory && e.Name == "a.txt");
        }
        finally { Directory.Delete(tmp, true); }
    }
}