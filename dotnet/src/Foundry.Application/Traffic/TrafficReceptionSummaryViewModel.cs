namespace Foundry.Application.Traffic;

/// <summary>
/// Read model of the traffic listener of a team space: when it last received an export, the exchanges it keeps, the
/// spans it ignored, the exchanges without response body, its team token masked, the body attributes it reads and its
/// retention in days (E2.2, E2.7, §11 Données); whether its team switched its reception off (E2.5).
/// </summary>
public sealed record TrafficReceptionSummaryViewModel(
    DateTimeOffset? LastReceivedAt,
    int Exchanges,
    int IgnoredSpans,
    long Incomplete,
    string? MaskedToken,
    IReadOnlyList<string> RequestBodyAttributes,
    IReadOnlyList<string> ResponseBodyAttributes,
    long RetentionDays,
    bool SwitchedOff);
