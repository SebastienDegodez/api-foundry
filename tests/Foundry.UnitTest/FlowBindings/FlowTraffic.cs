using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.FlowBindings;

/// <summary>
/// In-memory exchange log, traffic settings and clock of the team spaces: an export is kept as the OTLP reception keeps
/// it, its spans read by the domain into exchanges, each with the <c>service.name</c> the OTLP reader gives every span of
/// its resource and the span's <c>server.address</c>. The OTLP readers are proven by the infrastructure tests, the
/// reception by the integration tests.
/// </summary>
internal sealed class FlowTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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

    public static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", CultureInfo.InvariantCulture);

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];

    /// <summary>One export of these reads of a path by that service, on that host.</summary>
    public void Export(TeamSpaceId teamSpaceId, int reads, string path, string service, string? host)
    {
        var spans = new List<Span>();
        for (var read = 0; read < reads; read++)
        {
            var attributes = new Dictionary<string, string>
            {
                ["http.request.method"] = "GET",
                ["url.path"] = path,
                ["http.response.status_code"] = "200",
                [SpanAttributes.Service] = service,
                ["http.response.header.content-type"] = "application/json",
            };
            if (host is not null)
            {
                attributes["server.address"] = host;
            }
            spans.Add(new Span(SpanKind.Server, new SpanAttributes(attributes)));
        }
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans(spans).Receive(BodyAttributes.Standard())));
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
}
