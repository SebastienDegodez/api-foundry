using System.Globalization;
using Foundry.Application.Traffic;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficWorkflows;

/// <summary>
/// In-memory exchange log, traffic settings and clock of the payments team (the exchange log is an internal gateway,
/// in-memory by policy): sessions of calls kept as the OTLP reception keeps them, one export per group of sessions, their
/// calls interleaved as concurrent users make them. Each session has its own order and payment ids, its own correlation id
/// or trace id: every value the traffic carries is remembered, so that a scenario can check that none reaches a proposed
/// file. The OTLP readers are proven by the infrastructure tests, the reception by the integration tests.
/// </summary>
internal sealed class CorrelatedTraffic : TimeProvider, IExchangeLog, ITeamTrafficSettingsGateway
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
    private readonly HashSet<string> values = [];
    private int sessions;
    private int calls;

    /// <summary>Every value the kept calls carry: ids, correlation ids, trace ids.</summary>
    internal IReadOnlySet<string> Values => values;

    /// <summary>
    /// That many sessions, each calling these operations in order, each correlated by its own value of that request header,
    /// or, without header, by its own trace id only.
    /// </summary>
    internal void Sessions(TeamSpaceId teamSpaceId, int count, string header, IReadOnlyList<string> operations)
    {
        var numbers = Enumerable.Range(0, count).Select(_ => ++sessions).ToList();
        var spans = operations.SelectMany(operation => numbers.Select(number => Call(number, header, operation))).ToList();
        Append(teamSpaceId, new ReceivedTraffic(Now, new Spans(spans).Receive(BodyAttributes.Standard())));
    }

    private Span Call(int session, string header, string operation)
    {
        var order = Remembered($"ORD-{7000 + session:D5}");
        var payment = Remembered($"PAY-{9000 + session:D5}");
        var line = operation.Split(' ', 2);
        var path = line[1].Replace("{orderId}", order, StringComparison.Ordinal).Replace("{paymentId}", payment, StringComparison.Ordinal);
        var body = path.EndsWith("/payments", StringComparison.Ordinal) || path.StartsWith("/payments", StringComparison.Ordinal)
            ? $$"""{"id":"{{payment}}","status":"ACCEPTED"}"""
            : $$"""{"id":"{{order}}","status":"CREATED"}""";
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = line[0],
            ["url.path"] = path,
            ["http.response.status_code"] = line[0] == "POST" ? "201" : "200",
            [SpanAttributes.Service] = "order-api",
            ["http.response.header.content-type"] = "application/json",
            ["http.response.body.content"] = body,
        };
        if (header.Length == 0)
        {
            attributes[SpanAttributes.Trace] = Remembered($"{0xabc000L + session:x32}");
            return new Span(SpanKind.Server, new SpanAttributes(attributes));
        }

        attributes["http.request.header." + header] = Remembered($"journey-{session:D4}-c0ffee");
        attributes[SpanAttributes.Trace] = Remembered($"{0xdef000000L + ++calls:x32}");
        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }

    private string Remembered(string value)
    {
        values.Add(value);
        return value;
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
