using Foundry.Application.Traffic;

namespace Foundry.Api.Traffic;

/// <summary>
/// The traffic listener of the caller's team space, as zones 3 and 4 of the Sources screen show it (PRD §19): whether its
/// team switched it off (E2.5), whether it received traffic and when, its reception report, its team token masked, the
/// body attributes it reads, its retention, the endpoint a Collector exports to and the protocols it receives.
/// </summary>
internal sealed record TrafficView(
    bool Receiving,
    bool SwitchedOff,
    DateTime? LastReceivedAt,
    int Exchanges,
    int IgnoredSpans,
    long Incomplete,
    string? MaskedToken,
    IReadOnlyList<string> RequestBodyAttributes,
    IReadOnlyList<string> ResponseBodyAttributes,
    long RetentionDays,
    string Endpoint,
    IReadOnlyList<TrafficView.Protocol> Protocols)
{
    /// <summary>The protocols of OTLP Foundry receives (a method, not a field read once).</summary>
    private static IReadOnlyList<Protocol> Received() =>
    [
        new("grpc", ":4317", true),
        new("http-protobuf", ":4318 /v1/traces", true),
        new("http-json", ":4318 /v1/traces", true),
    ];

    /// <summary>A protocol of OTLP, its port and path, and whether Foundry receives it.</summary>
    internal sealed record Protocol(string Name, string Address, bool Received);

    public static TrafficView Of(TrafficReceptionSummaryViewModel summary, string endpoint) => new(
        summary.LastReceivedAt is not null && !summary.SwitchedOff,
        summary.SwitchedOff,
        summary.LastReceivedAt?.UtcDateTime,
        summary.Exchanges,
        summary.IgnoredSpans,
        summary.Incomplete,
        summary.MaskedToken,
        summary.RequestBodyAttributes,
        summary.ResponseBodyAttributes,
        summary.RetentionDays,
        endpoint,
        Received());
}
