using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// An HTTP server of the test's process, on a free port of the loopback, which gives every request the same answer, or each
/// target its own, and keeps what it received: what no mock of a contract can answer (an escape sequence, a failure of the server).
/// </summary>
internal sealed class LocalAnswers : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly ConcurrentQueue<Received> received = new();
    private readonly Func<string, (int Status, string Body)> answers;
    private readonly string mediaType;

    public LocalAnswers(int status, string body, string mediaType = "application/json")
        : this(_ => (status, body), mediaType)
    {
    }

    /// <summary>The answers to each target (<c>/api/portal/catalogue?scope=all</c>).</summary>
    public LocalAnswers(Func<string, (int Status, string Body)> answers, string mediaType = "application/json")
    {
        (this.answers, this.mediaType) = (answers, mediaType);
        Address = "http://127.0.0.1:" + ClientGenerateTests.FreePort();
        listener.Prefixes.Add(Address + "/");
        listener.Start();
        _ = ServeAsync();
    }

    /// <summary>The address of the server, without a final slash.</summary>
    public string Address { get; }

    public IReadOnlyList<Received> Requests => [.. received];

    public void Dispose() => listener.Close();

    private async Task ServeAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext exchange;
            try
            {
                exchange = await listener.GetContextAsync();
            }
            catch (Exception closed) when (closed is HttpListenerException or ObjectDisposedException)
            {
                return;
            }
            using var reader = new StreamReader(exchange.Request.InputStream, Encoding.UTF8);
            var headers = exchange.Request.Headers.AllKeys.ToDictionary(name => name!, name => exchange.Request.Headers[name]!, StringComparer.OrdinalIgnoreCase);
            received.Enqueue(new Received(exchange.Request.HttpMethod + " " + exchange.Request.RawUrl, headers, await reader.ReadToEndAsync()));
            var answer = answers(exchange.Request.RawUrl!);
            exchange.Response.StatusCode = answer.Status;
            exchange.Response.ContentType = mediaType;
            await exchange.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(answer.Body));
            exchange.Response.Close();
        }
    }

    /// <summary>A request the server received: its verb and target, its headers and its body.</summary>
    internal sealed record Received(string Line, IReadOnlyDictionary<string, string> Headers, string Body);
}
