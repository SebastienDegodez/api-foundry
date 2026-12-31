using System.Net;
using System.Net.Sockets;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// Free ports nothing else takes before the host or the container listens on them: under 32768, where Linux starts to give ports
/// by itself, and each one given once.
/// </summary>
internal static class FreePorts
{
    private static int lastPort = 20000 + (Environment.ProcessId % 10000);

    internal static int Next()
    {
        var port = Interlocked.Increment(ref lastPort);
        while (IsTaken(port))
        {
            port = Interlocked.Increment(ref lastPort);
        }
        return port;
    }

    private static bool IsTaken(int port)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port);
        try
        {
            listener.Start();
            return false;
        }
        catch (SocketException)
        {
            return true;
        }
    }
}
