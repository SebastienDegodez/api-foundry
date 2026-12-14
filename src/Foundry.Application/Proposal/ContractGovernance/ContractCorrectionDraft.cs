using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The corrected version of a contract, as Proposal reads it (E1.9, E1.15, E2.10): the contract key, the API it names, its
/// source and path, the repository branch it was read from (git only), its current and revised text, and one
/// <see cref="CorrectionFinding"/> per finding of its last audit, in their order. Filled by the adapter of Contract
/// governance from its own answer.
/// </summary>
public sealed record ContractCorrectionDraft(
    string Contract,
    ApiIdentity Api,
    string Source,
    string Path,
    RepositoryBranch? Branch,
    string Current,
    string Revised,
    IReadOnlyList<CorrectionFinding> Corrections)
{
    /// <summary>How many findings are corrected.</summary>
    public long Corrected() => Corrections.Count(correction => correction.IsCorrected());
}
