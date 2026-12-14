using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.ContractTrafficCoverage;

/// <summary>
/// In-memory exchange log, traffic settings and clock of the team spaces: an export is kept as the OTLP reception keeps
/// it, at the time it was received, its spans read by the domain into exchanges with their <c>service.name</c> and query;
/// each team space keeps its traffic 7 days, the standard retention. The OTLP readers are proven by the infrastructure
/// tests, the reception by the integration tests.
/// </summary>
internal sealed class CoverageTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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

    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-04T09:00:00Z", CultureInfo.InvariantCulture);

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];

    /// <summary>One export of these calls of that service, received that long ago.</summary>
    public void Export(TeamSpaceId teamSpaceId, string service, IEnumerable<Call> calls, TimeSpan ago) =>
        Append(teamSpaceId, new ReceivedTraffic(Now - ago, new Spans([.. calls.Select(call => Span(service, call))]).Receive(BodyAttributes.Standard())));

    /// <summary>One HAR file a person imported, its calls kept as the import keeps them: no flow, no trace.</summary>
    public void ImportHar(TeamSpaceId teamSpaceId, IEnumerable<Call> calls) =>
        Append(teamSpaceId, new ReceivedTraffic(Now, new Reception(
            new Exchanges(calls.Select(call => Exchange.Imported(
                new ExchangeRequest(
                    new RequestLine(new Foundry.Domain.Traffic.HttpMethod(call.Method), new RequestTarget(call.Path, call.Query)),
                    new HttpMessage(new Headers([]), null)),
                new ExchangeResponse(new StatusCode(call.Status), new HttpMessage(new Headers([]), new MessageBody("{}")))))),
            new IgnoredSpans(0))));

    private static Span Span(string service, Call call)
    {
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = call.Method,
            ["url.path"] = call.Path,
            ["http.response.status_code"] = call.Status.ToString(CultureInfo.InvariantCulture),
            [SpanAttributes.Service] = service,
            ["http.response.header.content-type"] = "application/json",
            ["http.response.body.content"] = "{}",
        };
        if (call.Query is not null)
        {
            attributes["url.query"] = call.Query;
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

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.Keys.ToHashSet();

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;

    public override DateTimeOffset GetUtcNow() => Now;

    /// <summary>One call a service answered, as its Collector exports it, with <c>200</c> unless it got another status.</summary>
    internal sealed record Call(string Method, string Path, string? Query, int Status = 200);
}
