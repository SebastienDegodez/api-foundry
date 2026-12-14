using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The corrected version of an audited contract (E1.9, E1.15): its key, the API it names, its source and path, the
/// repository branch it was read from (git only), its current and revised text, and one correction per finding of its
/// last audit, in their order.
/// </summary>
public sealed record ContractCorrectionViewModel(
    string Contract,
    ApiIdentity Api,
    string Source,
    string Path,
    RepositoryBranch? Branch,
    string Current,
    string Revised,
    IReadOnlyList<FindingCorrectionViewModel> Corrections)
{
    /// <summary>How many findings are corrected.</summary>
    public long Corrected() => Corrections.Count(correction => correction.IsCorrected());
}
