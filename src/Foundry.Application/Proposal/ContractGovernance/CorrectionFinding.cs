namespace Foundry.Application.Proposal;

/// <summary>
/// What became of one finding of a contract (E1.9), as Proposal reads it: its rule and citation, its arguments, its first
/// place (site and line) and how many places it has, the outcome (<c>corrected</c>, <c>no-close-component</c>,
/// <c>layout-not-supported</c>, <c>contract-changed</c>, <c>rule-not-corrected</c>) and, when corrected, the correction.
/// Filled by the adapter of Contract governance; no rule is decided here.
/// </summary>
public sealed record CorrectionFinding(
    string Rule,
    string Citation,
    IReadOnlyList<string> Arguments,
    string Site,
    int Line,
    int Places,
    string Outcome,
    string Correction)
{
    public const string Corrected = "corrected";

    public bool IsCorrected() => Corrected == Outcome;
}
