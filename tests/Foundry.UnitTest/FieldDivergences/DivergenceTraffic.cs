using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.FieldDivergences;

/// <summary>
/// In-memory exchange log, traffic settings and clock of the team spaces: an export is kept as the OTLP reception keeps it,
/// its spans read by the domain into exchanges, each with the <c>service.name</c> and the trace id the OTLP reader gives
/// every span. The OTLP readers are proven by the infrastructure tests, the reception by the integration tests.
/// </summary>
internal sealed class DivergenceTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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

    public ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(SettingsOf(teamSpaceId));

    public ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReceptionOf(teamSpaceId));

    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-04T09:30:00Z", CultureInfo.InvariantCulture);

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];
    private int traces;

    /// <summary>The trace id of the n-th call exported, on 32 hexadecimal characters.</summary>
    public static string Trace(int number) => number.ToString("x32", CultureInfo.InvariantCulture);

    /// <summary>One export of these calls by that service, each in a trace of its own, numbered in the order exported.</summary>
    public void Export(TeamSpaceId teamSpaceId, string service, IEnumerable<ServerCall> calls) =>
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans([.. calls.Select(call => Span(service, call))]).Receive(BodyAttributes.Standard())));

    private Span Span(string service, ServerCall call)
    {
        traces++;
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = call.Method,
            ["url.path"] = call.Path,
            ["http.response.status_code"] = call.Status.ToString(CultureInfo.InvariantCulture),
            [SpanAttributes.Service] = service,
            ["http.response.header.content-type"] = "application/json",
            [SpanAttributes.Trace] = Trace(traces),
            ["http.request.header.authorization"] = "Bearer secret-of-ines",
        };
        Put(attributes, "url.query", call.Query);
        Put(attributes, "http.request.body.content", call.RequestBody);
        Put(attributes, "http.response.body.content", call.ResponseBody);
        foreach (var (name, value) in call.ResponseHeaders)
        {
            attributes["http.response.header." + name] = value;
        }
        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }

    private static void Put(Dictionary<string, string> attributes, string name, string value)
    {
        if (value.Length != 0)
        {
            attributes[name] = value;
        }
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

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.Keys.ToHashSet();

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;

    public override DateTimeOffset GetUtcNow() => Now;

    /// <summary>One HTTP server call of a service, as its Collector records it.</summary>
    internal sealed record ServerCall(
        string Method, string Path, string Query, int Status, string RequestBody, string ResponseBody, IReadOnlyDictionary<string, string> ResponseHeaders);
}
