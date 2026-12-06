using System.Globalization;
using System.Text;
using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>
/// In-memory doubles of the gateways of the OTLP reception: the administrator's tokens, the teams' traffic settings, the
/// exchange log and the clock; the trace reader answers the spans a scenario prepared for a payload, in the encoding it
/// was prepared in, and counts the payloads it read. The OTLP protobuf reader, the reception on port 4318 and a standard
/// Collector in a container are proven by the Infrastructure and integration tests (Java: InMemoryTraffic).
/// </summary>
internal sealed class InMemoryTraffic : TimeProvider, ITrafficTokensGateway, ITeamTrafficSettingsGateway, ITraceReaderGateway, IExchangeLog
{
    public static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-03T14:02:00Z", CultureInfo.InvariantCulture);

    private readonly Dictionary<TrafficToken, TeamSpaceId> tokens = [];
    private readonly Dictionary<TeamSpaceId, TrafficSettings> settings = [];
    private readonly Dictionary<string, IReadOnlyList<Span>> payloads = [];
    private readonly Dictionary<string, TraceEncoding> encodings = [];
    private readonly Dictionary<TeamSpaceId, ReceptionSwitch> switches = [];
    private readonly Dictionary<TeamSpaceId, List<ReceivedTraffic>> log = [];
    private DateTimeOffset now = Now;

    /// <summary>How many payloads the trace reader read.</summary>
    public int Read { get; private set; }

    public void Issue(TrafficToken token, TeamSpaceId teamSpaceId) => tokens[token] = teamSpaceId;

    public void Configure(TeamSpaceId teamSpaceId, TrafficSettings teamSettings) => settings[teamSpaceId] = teamSettings;

    /// <summary>A protobuf payload the trace reader reads as these spans.</summary>
    public ReadOnlyMemory<byte> Payload(IReadOnlyList<Span> spans) => Payload(TraceEncoding.Protobuf, spans);

    /// <summary>A payload the trace reader reads as these spans in this encoding only.</summary>
    public ReadOnlyMemory<byte> Payload(TraceEncoding encoding, IReadOnlyList<Span> spans)
    {
        var name = "export-" + payloads.Count;
        payloads[name] = [.. spans];
        encodings[name] = encoding;
        return Encoding.UTF8.GetBytes(name);
    }

    public void SwitchOff(TeamSpaceId teamSpaceId) => switches[teamSpaceId] = ReceptionSwitch.Off;

    public void TravelTo(DateTimeOffset moment) => now = moment;

    public override DateTimeOffset GetUtcNow() => now;

    public TeamSpaceId? TeamSpaceOf(TrafficToken token) => tokens.GetValueOrDefault(token);

    public TrafficToken? TokenOf(TeamSpaceId teamSpaceId) =>
        tokens.Where(issued => issued.Value.Equals(teamSpaceId)).Select(issued => issued.Key).FirstOrDefault();

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => settings.GetValueOrDefault(teamSpaceId) ?? TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => switches.GetValueOrDefault(teamSpaceId, ReceptionSwitch.On);

    public IReadOnlyList<Span> Spans(TraceEncoding encoding, ReadOnlyMemory<byte> payload)
    {
        Read++;
        var name = Encoding.UTF8.GetString(payload.Span);
        return payloads.TryGetValue(name, out var spans) && encodings[name] == encoding
            ? spans
            : throw new TracesNotReadableException(new ArgumentException("not a payload of " + encoding));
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
}
