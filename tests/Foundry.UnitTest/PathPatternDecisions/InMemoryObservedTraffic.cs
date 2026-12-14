using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.PathPatternDecisions;

/// <summary>
/// In-memory doubles of Traffic observation's gateways the path patterns read through <c>ListObservedExchanges</c>: the
/// exchange log, the team's standard traffic settings and the clock. The OTLP reception that fills the real log is proven
/// by the traffic reception tests.
/// </summary>
internal sealed class InMemoryObservedTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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

    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", CultureInfo.InvariantCulture);

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];

    /// <summary>The team space received these calls (<c>GET /orders/C-1042</c>), each answered 200 with a body.</summary>
    public void Receive(TeamSpaceId teamSpaceId, IEnumerable<string> calls)
    {
        var spans = calls.Select(call => call.Split(' ', 2)).Select(call => new Span(SpanKind.Server, new SpanAttributes(new Dictionary<string, string>
        {
            ["http.request.method"] = call[0],
            ["url.path"] = call[1],
            [SpanAttributes.Service] = Foundry.UnitTest.Traffic.ContractServices.Of(call[1]),
            ["http.response.status_code"] = "200",
            ["http.response.body.content"] = "{\"ok\":true}",
            ["http.response.header.content-type"] = "application/json",
        })));
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans([.. spans]).Receive(BodyAttributes.Standard())));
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
}
