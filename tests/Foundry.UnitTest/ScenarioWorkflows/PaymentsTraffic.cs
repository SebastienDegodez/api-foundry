using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// In-memory exchange log, traffic settings and clock of the payments team (the exchange log is an internal gateway,
/// in-memory by policy): an export is kept as the OTLP reception keeps it, its spans read by the domain into exchanges with
/// their response headers and bodies. The OTLP readers are proven by the infrastructure tests, the reception by the
/// integration tests.
/// </summary>
internal sealed class PaymentsTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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
    private const string Json = "application/json";

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];

    /// <summary>
    /// That many calls of <c>METHOD /path</c> answered <c>201</c> with this <c>Location</c> header and this JSON body, as one
    /// export of the team.
    /// </summary>
    internal void Creations(TeamSpaceId teamSpaceId, string operation, int count, string location, string body) =>
        Answered(teamSpaceId, operation, 201, count, new Dictionary<string, string> { ["http.response.header.location"] = location }, body);

    /// <summary>
    /// That many calls of <c>METHOD /path</c> answered with this status, these response headers and this JSON body, as one
    /// export of the team.
    /// </summary>
    internal void Answered(TeamSpaceId teamSpaceId, string operation, int status, int count, IReadOnlyDictionary<string, string> headers, string body)
    {
        var call = operation.Split(' ', 2);
        var spans = Enumerable.Range(0, count).Select(_ =>
        {
            var attributes = new Dictionary<string, string>
            {
                ["http.request.method"] = call[0],
                ["url.path"] = call[1],
                ["http.response.status_code"] = status.ToString(CultureInfo.InvariantCulture),
                [SpanAttributes.Service] = "order-api",
                ["http.response.header.content-type"] = Json,
                ["http.response.body.content"] = body,
            };
            foreach (var (name, value) in headers)
            {
                attributes[name] = value;
            }

            return new Span(SpanKind.Server, new SpanAttributes(attributes));
        }).ToList();
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans(spans).Receive(BodyAttributes.Standard())));
    }

    public void Append(TeamSpaceId teamSpaceId, ReceivedTraffic traffic)
    {
        if (!log.TryGetValue(teamSpaceId, out var received))
        {
            received = [];
            log[teamSpaceId] = received;
        }

        received.Add(traffic);
    }

    public TrafficHistory History(TeamSpaceId teamSpaceId) => new([.. log.GetValueOrDefault(teamSpaceId) ?? []]);

    public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
    {
        // nothing expires within a scenario
    }

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.Keys.ToHashSet();

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;

    public override DateTimeOffset GetUtcNow() => Now;
}
