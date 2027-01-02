using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficCounts;

/// <summary>
/// The traffic one replica keeps in memory since it started, as the OTLP reception keeps it: each export of a Collector
/// read by the domain into exchanges, received at the time of the clock, with the <c>service.name</c> and the trace id the
/// OTLP reader gives every span. Lost when the replica stops, as <c>InMemoryExchangeLog</c> is. The OTLP readers are
/// proven by the infrastructure tests, the reception by the integration tests.
/// </summary>
internal sealed class ReplicaTraffic(TimeProvider clock) : IExchangeLog
{
    public ValueTask AppendAsync(TeamSpaceId teamSpaceId, ReceivedTraffic traffic, CancellationToken cancellationToken)
    {
        Append(teamSpaceId, traffic);
        return ValueTask.CompletedTask;
    }

    public ValueTask<TrafficHistory> HistoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(History(teamSpaceId));

    public ValueTask ForgetBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        ForgetBefore(teamSpaceId, oldestKept);
        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(TeamSpaces());

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];
    private int traces;

    /// <summary>One export of these calls by that service, each in a trace of its own.</summary>
    public void Export(TeamSpaceId teamSpaceId, string service, IEnumerable<ServerCall> calls) =>
        Append(teamSpaceId, new ReceivedTraffic(
            clock.GetUtcNow(), new Spans([.. calls.Select(call => Span(service, call))]).Receive(BodyAttributes.Standard())));

    /// <summary>One export of these spans, as the OTLP reader gives them, server and client spans alike.</summary>
    public void Export(TeamSpaceId teamSpaceId, IEnumerable<Span> spans) =>
        Append(teamSpaceId, new ReceivedTraffic(clock.GetUtcNow(), new Spans(spans).Receive(BodyAttributes.Standard())));

    /// <summary>One HAR file of these calls, as its import keeps it: of no service.</summary>
    public void Import(TeamSpaceId teamSpaceId, IEnumerable<ServerCall> calls)
    {
        var exported = new Spans([.. calls.Select(call => Span("har", call))]).Receive(BodyAttributes.Standard()).Exchanges.All;
        Append(teamSpaceId, new ReceivedTraffic(
            clock.GetUtcNow(), new Reception(new Exchanges([.. exported.Select(exchange => Exchange.Imported(exchange.Request, exchange.Response))]), new IgnoredSpans(0))));
    }

    private Span Span(string service, ServerCall call)
    {
        traces++;
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = call.Method,
            ["url.path"] = call.Path,
            ["http.response.status_code"] = call.Status.ToString(CultureInfo.InvariantCulture),
            [SpanAttributes.Service] = service,
            ["http.request.header.content-type"] = "application/json",
            ["http.response.header.content-type"] = "application/json",
            [SpanAttributes.Trace] = traces.ToString("x32", CultureInfo.InvariantCulture),
        };
        if (call.RequestBody.Length != 0)
        {
            attributes["http.request.body.content"] = call.RequestBody;
        }
        if (call.ResponseBody.Length != 0)
        {
            attributes["http.response.body.content"] = call.ResponseBody;
        }
        foreach (var name in call.ResponseHeaders ?? [])
        {
            attributes["http.response.header." + name] = "1";
        }
        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }

    public void Append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic)
    {
        if (!log.TryGetValue(teamSpaceId, out var received))
        {
            log[teamSpaceId] = received = [];
        }
        received.Add(traffic);
    }

    public TrafficHistory History(TeamSpaceId teamSpaceId) => new(log.GetValueOrDefault(teamSpaceId) ?? []);

    public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept) =>
        log.GetValueOrDefault(teamSpaceId)?.RemoveAll(traffic => traffic.ReceivedAt < oldestKept);

    /// <summary>All the traffic of this team space goes, as when that of the others takes its room.</summary>
    public void Evict(TeamSpaceId teamSpaceId) => log.Remove(teamSpaceId);

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.Keys.ToHashSet();

    /// <summary>One HTTP server call of a service, as its Collector records it, with the names of its response headers.</summary>
    internal sealed record ServerCall(
        string Method, string Path, int Status, string RequestBody, string ResponseBody, IReadOnlyList<string>? ResponseHeaders = null);
}
