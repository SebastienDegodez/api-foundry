namespace Foundry.Application.Traffic;

/// <summary>
/// The report of one HAR import: the exchanges it added, the entries it ignored (another host, or no HTTP call) and the
/// exchanges without their response body (E2.17).
/// </summary>
public sealed record HarImportReport(int Exchanges, int Ignored, long Incomplete);
