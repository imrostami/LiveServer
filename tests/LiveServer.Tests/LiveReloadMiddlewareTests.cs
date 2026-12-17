using System.Text;
using LiveServer.Watch;
using Microsoft.AspNetCore.Http;

namespace LiveServer.Tests;

public class LiveReloadMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_InjectsScriptIntoHtml()
    {
        var context = CreateContext("/index.html");
        var body = new MemoryStream();
        context.Response.Body = body;

        await LiveReloadMiddleware.InvokeAsync(context, async () =>
        {
            context.Response.ContentType = "text/html";
            await context.Response.WriteAsync("<html><body>hi</body></html>");
        });

        var result = Encoding.UTF8.GetString(body.ToArray());

        Assert.Contains(
            "<script src=\"/__liveserver/client.js\"></script></body>",
            result);
        Assert.Equal(Encoding.UTF8.GetByteCount(result), context.Response.ContentLength);
        Assert.Same(body, context.Response.Body);
    }

    [Fact]
    public async Task InvokeAsync_LeavesNonHtmlResponsesUnchanged()
    {
        var context = CreateContext("/app.js");
        var body = new MemoryStream();
        context.Response.Body = body;

        await LiveReloadMiddleware.InvokeAsync(context, async () =>
        {
            context.Response.ContentType = "application/javascript";
            await context.Response.WriteAsync("console.log('a');");
        });

        Assert.Equal("console.log('a');", Encoding.UTF8.GetString(body.ToArray()));
        Assert.Same(body, context.Response.Body);
    }

    [Fact]
    public async Task InvokeAsync_RestoresBodyWhenNextThrows()
    {
        var context = CreateContext("/index.html");
        var body = new MemoryStream();
        context.Response.Body = body;

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            LiveReloadMiddleware.InvokeAsync(
                context,
                () => throw new InvalidOperationException("boom")));

        Assert.Same(body, context.Response.Body);
    }

    [Fact]
    public void InsertReloadScript_DoesNotDuplicateScript()
    {
        const string html =
            "<html><body><script src=\"/__liveserver/client.js\"></script></body></html>";

        Assert.Equal(html, LiveReloadMiddleware.InsertReloadScript(html));
    }

    private static DefaultHttpContext CreateContext(string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = path;
        return context;
    }
}
