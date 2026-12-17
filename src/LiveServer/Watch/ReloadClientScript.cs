namespace LiveServer.Watch;

public static class ReloadClientScript
{
    public const string Content = """
        (function () {
          if (window.__ls) return;
          window.__ls = true;

          function connect() {
            try {
              var source = new EventSource('/__liveserver/events');
              source.addEventListener('css', function (event) {
                try {
                  JSON.parse(event.data);
                  document.querySelectorAll('link[rel="stylesheet"]').forEach(function (link) {
                    var url = new URL(link.href, location.href);
                    url.searchParams.set('_ls', Date.now());
                    link.href = url.toString();
                  });
                } catch (err) {
                  location.reload();
                }
              });
              source.addEventListener('reload', function () { location.reload(); });
              source.addEventListener('image', function () { location.reload(); });
              source.onerror = function () {
                setTimeout(connect, 1000);
                source.close();
              };
            } catch (e) {
              setTimeout(connect, 2000);
            }
          }

          connect();
        })();
        """;
}
