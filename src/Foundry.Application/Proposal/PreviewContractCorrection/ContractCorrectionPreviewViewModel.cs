using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Proposal.DeliveryPreviewViewModel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read model of the pull request a contract correction would open (E1.9, E1.15; PRD §19, Prévisualisation avant PR, zone
/// 3): the contract, its file, the repository and branch it would land on, whether it can be delivered there, its added and
/// removed lines and its diff, why each change, the title and body in the team space's language, the corrected text to
/// download and its digest, which the pull request must still hold when it opens; the compatibility of the corrected
/// contract with the current one (E1.14); and the checks of E1.10 run on the corrected contract and the pull request text,
/// as before any delivery (PRD §19, Prévisualisation avant PR, zone 5).
/// </summary>
public sealed record ContractCorrectionPreviewViewModel(
    string Contract,
    string ApiName,
    string ApiVersion,
    string Source,
    string Path,
    ContractCorrectionPreviewViewModel.TargetViewModel Target,
    bool Deliverable,
    string Branch,
    int AddedLines,
    int RemovedLines,
    ValueList<DiffLine> Diff,
    IReadOnlyList<FindingCorrectionViewModel> Corrections,
    long Corrected,
    string Title,
    string Body,
    string Revised,
    string Digest,
    ContractCompatibilityViewModel Compatibility,
    DeliveryVerdict Checks)
{
    /// <summary>
    /// The repository and base branch the pull request opens onto, the primary source the contract was read from; empty
    /// names for a contract read in Microcks.
    /// </summary>
    public sealed record TargetViewModel(string Forge, string Repository, string Base);
}
