namespace Foundry.Application.Traffic;

/// <summary>
/// The report of one export: the exchanges it gave, the spans it ignored and the exchanges without their response body
/// (E2.3, E2.7).
/// </summary>
public sealed record ReceptionReport(int Exchanges, int IgnoredSpans, long Incomplete);
