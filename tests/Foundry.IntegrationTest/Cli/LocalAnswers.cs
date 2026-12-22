using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// An HTTP server of the test's process, on a free port of the loopback, which gives every request the same answer and keeps
/// what it received: what no mock of a contract can answer (an escape sequence, a failure of the server).
/// </summary>
internal sealed class LocalAnswers : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly ConcurrentQueue<Received> received = new();
    private readonly (int Status, string MediaType, string Body) answer;

    public LocalAnswers(int status, string body, string mediaType = "application/json")
    {
        answer = (status, mediaType, body);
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
            exchange.Response.StatusCode = answer.Status;
            exchange.Response.ContentType = answer.MediaType;
            await exchange.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(answer.Body));
            exchange.Response.Close();
        }
    }

    /// <summary>A request the server received: its verb and target, its headers and its body.</summary>
    internal sealed record Received(string Line, IReadOnlyDictionary<string, string> Headers, string Body);
}
