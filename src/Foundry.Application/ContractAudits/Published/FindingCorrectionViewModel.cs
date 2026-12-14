namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// What became of one finding (E1.9): its rule (<c>audit.references</c>) and citation (<c>audit.references v1</c>), its
/// arguments, its first place (site and line) and how many places it has, the outcome (<c>corrected</c>,
/// <c>no-close-component</c>, <c>layout-not-supported</c>, <c>contract-changed</c>, <c>rule-not-corrected</c>) and,
/// when corrected, the correction: the new reference, or the status of the added response.
/// </summary>
public sealed record FindingCorrectionViewModel(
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
