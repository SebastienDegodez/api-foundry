using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// A relay between Foundry and the shared Microcks of the run, on the loopback: every request Foundry sends to Microcks goes
/// through it, is recorded by its method and its path, and is passed on as it came; Microcks's answer is given back as it
/// came. It proves what Foundry asks of Microcks, not what Microcks holds.
/// </summary>
internal sealed class MicrocksRelay : IDisposable
{
    private static readonly HttpClient Forward = new(new SocketsHttpHandler { AllowAutoRedirect = false });

    private readonly HttpListener listener;
    private readonly Uri microcks;
    private readonly List<string> requests = [];
    private readonly List<string?> authorizations = [];
    private readonly CancellationTokenSource stop = new();
    private readonly Task relaying;

    public MicrocksRelay(Uri microcks)
    {
        this.microcks = microcks;
        (listener, Address) = Listening();
        relaying = Task.Run(RelayAsync);
    }

    /// <summary>The address Foundry is given as its Microcks.</summary>
    public Uri Address { get; }

    /// <summary>Each request relayed, <c>METHOD /path?query</c>, in the order they came.</summary>
    public IReadOnlyList<string> Requests
    {
        get
        {
            lock (requests)
            {
                return [.. requests];
            }
        }
    }

    /// <summary>What each request relayed carried as its <c>Authorization</c>, in the order they came; none for an anonymous one.</summary>
    public IReadOnlyList<string?> Authorizations
    {
        get
        {
            lock (requests)
            {
                return [.. authorizations];
            }
        }
    }

    public void Dispose()
    {
        stop.Cancel();
        listener.Close();
        try
        {
            relaying.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
            // The listener closed under a pending request: nothing more is relayed.
        }

        stop.Dispose();
    }

    private async Task RelayAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception closed) when (closed is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            _ = Task.Run(() => AnswerAsync(context));
        }
    }

    private async Task AnswerAsync(HttpListenerContext context)
    {
        var path = context.Request.RawUrl ?? "/";
        lock (requests)
        {
            requests.Add(context.Request.HttpMethod + " " + path);
            authorizations.Add(context.Request.Headers["Authorization"]);
        }

        using var request = new HttpRequestMessage(new HttpMethod(context.Request.HttpMethod), new Uri(microcks, path.TrimStart('/')));
        if (context.Request.HasEntityBody)
        {
            using var body = new MemoryStream();
            await context.Request.InputStream.CopyToAsync(body);
            request.Content = new ByteArrayContent(body.ToArray());
            if (context.Request.ContentType is { } type)
            {
                request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(type);
            }
        }

        foreach (var name in new[] { "Accept", "Authorization" })
        {
            if (context.Request.Headers[name] is { } value)
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }
        }

        try
        {
            using var answer = await Forward.SendAsync(request, stop.Token);
            context.Response.StatusCode = (int)answer.StatusCode;
            context.Response.ContentType = answer.Content.Headers.ContentType?.ToString();
            await answer.Content.CopyToAsync(context.Response.OutputStream, stop.Token);
        }
        catch (Exception unanswered) when (unanswered is HttpRequestException or OperationCanceledException)
        {
            context.Response.StatusCode = (int)HttpStatusCode.BadGateway;
        }
        finally
        {
            context.Response.Close();
        }
    }

    // Another process may take a port between the moment it is found free and the moment the relay listens on it: another is then tried.
    private static (HttpListener Listener, Uri Address) Listening()
    {
        for (var left = 5; ; left--)
        {
            var address = new Uri($"http://127.0.0.1:{FreePort()}/");
            var listener = new HttpListener();
            listener.Prefixes.Add(address.ToString());
            try
            {
                listener.Start();
                return (listener, address);
            }
            catch (HttpListenerException) when (left > 1)
            {
                listener.Close();
            }
        }
    }

    private static int FreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }
}
