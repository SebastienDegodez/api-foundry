using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Connections;

namespace Foundry.Api.Traffic;

/// <summary>
/// The connections of the OTLP receiver (E2.1, §11 Innocuité): at most <c>max-connections</c> open, at most
/// <c>max-connections-per-address</c> from one remote address, beyond closed as soon as accepted. Each connection must
/// deliver the headers of a request within the read timeout of its opening, and, kept alive, of the end of the previous
/// answer, else it is closed: a client that sends nothing, or a byte at a time, never holds a connection longer, and no
/// client can keep the others' Collectors out. The HTTP and gRPC servers share them: a Kestrel connection middleware
/// (<see cref="Opened"/>) and the request handler (<see cref="Requested"/>, <see cref="Finished"/>).
/// </summary>
internal sealed class OtlpConnections(OtlpLimits limits, TimeProvider clock)
{
    private readonly ConnectionCount count = new(limits.MaxConnections, limits.MaxConnectionsPerAddress);
    private readonly ConcurrentDictionary<string, Live> live = new(StringComparer.Ordinal);
    private long expired;

    /// <summary>A connection was accepted: kept within the bounds, awaiting a request, until it closes.</summary>
    public async Task Opened(ConnectionContext connection, ConnectionDelegate next)
    {
        var address = Address(connection);
        if (!count.Admitted(address))
        {
            // Stryker disable once Statement : a connection middleware that returns without its next closes the connection too
            connection.Abort();
            return;
        }

        var opened = new Live(connection, () => Interlocked.Increment(ref expired));
        live[connection.ConnectionId] = opened;
        try
        {
            AwaitRequest(opened);
            await next(connection);
        }
        finally
        {
            live.TryRemove(connection.ConnectionId, out _);
            opened.Closed();
            count.Released(address);
        }
    }

    /// <summary>
    /// The headers of a request arrived: no deadline while it, or another request of the same HTTP/2 connection, is read
    /// (the read timeout of its body bounds it) and answered; the next request is awaited once all are answered or
    /// closed (<see cref="Finished"/>).
    /// </summary>
    public void Requested(HttpContext request)
    {
        if (live.TryGetValue(request.Connection.Id, out var connection))
        {
            connection.Requested();
        }
    }

    /// <summary>A request was answered, or closed: counted out once.</summary>
    public void Finished(HttpContext request)
    {
        if (live.TryGetValue(request.Connection.Id, out var connection) && connection.Finished())
        {
            AwaitRequest(connection);
        }
    }

    /// <summary>The connections open now, for the tests of the bounds.</summary>
    public int Open() => count.Open();

    /// <summary>The connections closed so far because no request came within the read timeout, for the tests.</summary>
    public long Expired() => Interlocked.Read(ref expired);

    private void AwaitRequest(Live connection) => connection.Await(clock, limits.ReadTimeout);

    // Stryker disable once String : a connection without IP address (none on the receiver's TCP sockets) is counted under one key, whatever its text
    private static string Address(ConnectionContext connection) =>
        connection.RemoteEndPoint is IPEndPoint remote ? remote.Address.ToString() : string.Empty;

    /// <summary>One open connection: the requests it is reading, and its deadline when it reads none.</summary>
    private sealed class Live(ConnectionContext connection, Action expiring)
    {
        private readonly Lock gate = new();
        private ITimer? deadline;
        private int requests;
        private long generation;
        private bool closed;

        /// <summary>Closes the connection unless a request arrives within the read timeout.</summary>
        public void Await(TimeProvider clock, TimeSpan readTimeout)
        {
            lock (gate)
            {
                deadline?.Dispose();
                deadline = null;
                generation++;
                if (closed || requests > 0)
                {
                    return;
                }

                var awaited = generation;
                deadline = clock.CreateTimer(_ => Expired(awaited), null, readTimeout, Timeout.InfiniteTimeSpan);
            }
        }

        public void Requested()
        {
            lock (gate)
            {
                deadline?.Dispose();
                deadline = null;
                generation++;
                requests++;
            }
        }

        /// <summary>Counts a request out; whether none is left, the next one then awaited.</summary>
        public bool Finished()
        {
            lock (gate)
            {
                requests = Math.Max(0, requests - 1);
                return requests == 0 && !closed;
            }
        }

        private void Expired(long awaited)
        {
            lock (gate)
            {
                if (requests > 0 || closed || awaited != generation)
                {
                    return;
                }

                deadline = null;
            }

            expiring();
            connection.Abort();
        }

        public void Closed()
        {
            lock (gate)
            {
                closed = true;
                deadline?.Dispose();
                deadline = null;
            }
        }
    }
}
