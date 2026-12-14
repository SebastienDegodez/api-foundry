using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficDeduplication;

/// <summary>
/// In-memory doubles of Traffic observation's gateways the candidates read through <c>ListObservedExchanges</c>: the
/// exchange log, the team's standard traffic settings and the clock. The OTLP reception that fills the real log is proven
/// by the traffic reception tests.
/// </summary>
internal sealed class InMemoryObservedCalls : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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
    private const string Json = "application/json";

    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];

    /// <summary>
    /// The team space received <paramref name="times"/> times the call <c>GET /pastry/Chou</c> answered
    /// <paramref name="status"/>, with these bodies (blank: none), in JSON.
    /// </summary>
    public void Receive(TeamSpaceId teamSpaceId, int times, string request, int status, string requestBody, string responseBody)
    {
        var span = ServerSpan(request, status, requestBody, responseBody);
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans(Enumerable.Repeat(span, times).ToList()).Receive(BodyAttributes.Standard())));
    }

    private static Span ServerSpan(string request, int status, string requestBody, string responseBody)
    {
        var parts = request.Split(' ', 2);
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = parts[0],
            ["url.path"] = parts[1],
            [SpanAttributes.Service] = Foundry.UnitTest.Traffic.ContractServices.Of(parts[1]),
            ["http.response.status_code"] = status.ToString(CultureInfo.InvariantCulture),
            ["http.request.header.content-type"] = Json,
            ["http.response.header.content-type"] = Json,
        };
        if (!string.IsNullOrWhiteSpace(requestBody))
        {
            attributes["http.request.body.content"] = requestBody;
        }
        if (!string.IsNullOrWhiteSpace(responseBody))
        {
            attributes["http.response.body.content"] = responseBody;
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

    /// <summary>Nothing expires within a scenario.</summary>
    public void ForgetBefore(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept)
    {
    }

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.Keys.ToHashSet();

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;

    public override DateTimeOffset GetUtcNow() => Now;
}
