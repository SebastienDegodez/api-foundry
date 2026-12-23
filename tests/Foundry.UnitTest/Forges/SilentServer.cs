using System.Net;
using System.Net.Sockets;

namespace Foundry.UnitTest.Forges;

/// <summary>A loopback server that takes every connection, as the system does for a listening socket, and never answers.</summary>
internal sealed class SilentServer : IDisposable
{
    /// <summary>The timeout a test gives the client that asks it.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);

    /// <summary>How long a client that keeps its timeout takes at most, on a busy machine.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    public SilentServer() => listener.Start();

    public Uri Uri => new("http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");

    public void Dispose() => listener.Dispose();
}
