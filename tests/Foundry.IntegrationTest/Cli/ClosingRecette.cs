using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// A recette on HTTPS that reads each request whole, then closes its connection cleanly without a word of an answer, as a
/// service that stops, or a proxy before it: the case where an HTTP client sends the request again by itself. It keeps the text
/// of every request, and counts the tunnels of <see cref="ProxyAddress"/>, a proxy that leads to it.
/// </summary>
internal sealed class ClosingRecette : IDisposable
{
    private readonly RecetteCertificate certificate = new();
    private readonly TcpListener recette = new(IPAddress.Loopback, 0);
    private readonly TcpListener proxy = new(IPAddress.Loopback, 0);
    private readonly ConcurrentQueue<string> received = new();
    private int tunnels;

    public ClosingRecette()
    {
        recette.Start();
        proxy.Start();
        _ = EachAsync(recette, ReadThenCloseAsync);
        _ = EachAsync(proxy, TunnelAsync);
    }

    /// <summary>The address its team declares.</summary>
    public string Address => "https://localhost:" + ((IPEndPoint)recette.LocalEndpoint).Port + "/v2";

    public string ProxyAddress => "http://" + proxy.LocalEndpoint;

    public string CertificateFile => certificate.File;

    /// <summary>The requests received, each as it was written: its line, its headers, its body.</summary>
    public IReadOnlyList<string> Requests => [.. received];

    public int Tunnels => tunnels;

    public void Dispose()
    {
        recette.Dispose();
        proxy.Dispose();
        certificate.Dispose();
    }

    private static async Task EachAsync(TcpListener listener, Func<TcpClient, Task> serve)
    {
        try
        {
            while (true)
            {
                _ = serve(await listener.AcceptTcpClientAsync());
            }
        }
        catch (Exception closed) when (closed is SocketException or ObjectDisposedException or InvalidOperationException)
        {
            // The test is over.
        }
    }

    private async Task ReadThenCloseAsync(TcpClient client)
    {
        using var connection = client;
        await using var tls = new SslStream(client.GetStream());
        await tls.AuthenticateAsServerAsync(certificate.Served);
        received.Enqueue(await RequestAsync(tls));
        await tls.ShutdownAsync();
        client.Client.Shutdown(SocketShutdown.Send);
    }

    private async Task TunnelAsync(TcpClient client)
    {
        using var connection = client;
        await RequestAsync(client.GetStream());
        Interlocked.Increment(ref tunnels);
        using var target = new TcpClient();
        await target.ConnectAsync((IPEndPoint)recette.LocalEndpoint);
        await client.GetStream().WriteAsync("HTTP/1.1 200 Connection established\r\n\r\n"u8.ToArray());
        await Task.WhenAny(client.GetStream().CopyToAsync(target.GetStream()), target.GetStream().CopyToAsync(client.GetStream()));
        client.Client.Shutdown(SocketShutdown.Send);
    }

    /// <summary>One request, read to the end of the body its length announces.</summary>
    private static async Task<string> RequestAsync(Stream stream)
    {
        var text = new StringBuilder();
        var one = new byte[1];
        while (!IsWhole(text.ToString()) && await stream.ReadAsync(one) > 0)
        {
            text.Append((char)one[0]);
        }

        return text.ToString();
    }

    private static bool IsWhole(string text)
    {
        const string length = "\r\nContent-Length: ";
        var head = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        var said = text.IndexOf(length, StringComparison.OrdinalIgnoreCase);
        return head >= 0 && (said < 0 || said > head
            || text.Length - head - 4 >= int.Parse(text[(said + length.Length)..].Split('\r')[0], System.Globalization.CultureInfo.InvariantCulture));
    }
}
