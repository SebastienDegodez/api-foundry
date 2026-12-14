using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.ContractFromTraffic;

/// <summary>
/// In-memory exchange log, traffic settings and clock of the team spaces: an export is kept as the OTLP reception keeps
/// it, its spans read by the domain into exchanges with their <c>service.name</c>, request and response bodies and query.
/// The OTLP readers are proven by the traffic adapter tests, the reception by the receiver's integration tests.
/// </summary>
internal sealed class OrdersTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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

    private const string Json = "application/json";
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-04T09:00:00Z", CultureInfo.InvariantCulture);

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];

    /// <summary>One export of these calls of that service.</summary>
    public void Export(TeamSpaceId teamSpaceId, string service, IEnumerable<Call> calls) =>
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans([.. calls.Select(call => Span(service, call))]).Receive(BodyAttributes.Standard())));

    /// <summary>Forgets the oldest receptions of the team space, as the bounded log does once it is full.</summary>
    public void ForgetOldest(TeamSpaceId teamSpaceId, int receptions)
    {
        var kept = log.GetValueOrDefault(teamSpaceId) ?? [];
        kept.RemoveRange(0, Math.Min(receptions, kept.Count));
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

    public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
    {
        // nothing expires within a scenario
    }

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.Keys.ToHashSet();

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;

    public override DateTimeOffset GetUtcNow() => Now;

    private static Span Span(string service, Call call)
    {
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = call.Method,
            ["url.path"] = call.Path,
            ["http.response.status_code"] = call.Status.ToString(CultureInfo.InvariantCulture),
            [SpanAttributes.Service] = service,
            ["http.response.header.content-type"] = Json,
        };
        if (call.Query is { } query)
        {
            attributes["url.query"] = query;
        }
        if (call.RequestBody is { } request)
        {
            attributes["http.request.body.content"] = request;
            attributes["http.request.header.content-type"] = Json;
        }
        if (call.ResponseBody is { } response)
        {
            attributes["http.response.body.content"] = response;
        }
        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }

    /// <summary>One call a service answered, as its Collector exports it.</summary>
    public sealed record Call(string Method, string Path, string? Query, string? RequestBody, int Status, string? ResponseBody)
    {
        public static Call Post(string path, string requestBody, string responseBody) => new("POST", path, null, requestBody, 201, responseBody);

        public static Call Get(string path, string responseBody) => new("GET", path, null, null, 200, responseBody);

        public Call WithQuery(string text) => this with { Query = text };
    }
}
