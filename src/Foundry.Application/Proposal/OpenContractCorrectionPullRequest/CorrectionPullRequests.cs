using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.Proposal.ContractCorrections;

namespace Foundry.Application.Proposal;

/// <summary>
/// Opens the pull request of a prepared correction, after an audit or to the traffic (E1.9, E1.15, E2.10, principle 1). A
/// contract read in Microcks is refused (<see cref="ContractNotInRepositoryException"/>, E2.4); the base is the repository
/// and branch the contract was read from, which the team space must allow (<see cref="ForgeRepositoryNotFoundException"/>,
/// §11 Isolation); the corrected text must be the one previewed, for that repository and branch
/// (<see cref="ContractCorrectionOutdatedException"/>) and change something (<see cref="ContractCorrectionEmptyException"/>);
/// then the forge opens it, once the checks of E1.10 find no failure (<c>DeliveryBlockedException</c>, P-I5). Once opened,
/// it is journaled in the name of the person who opened it, so that the overview lists it with the other deliveries
/// (E1.13). The use case reads whether the team space reaches the repository and passes it.
/// </summary>
internal static class CorrectionPullRequests
{
    public static RepositoryBranch BaseOf(PreparedCorrection prepared) =>
        prepared.Correction.Branch ?? throw new ContractNotInRepositoryException(prepared.Correction.Contract);

    /// <summary>Refuses a correction that cannot open: one the team space does not reach, not the one previewed, or with nothing corrected.</summary>
    public static void Admitted(PreparedCorrection prepared, string previewed, bool reaches)
    {
        var contract = prepared.Correction.Contract;
        var @base = BaseOf(prepared);
        if (!reaches)
        {
            throw new ForgeRepositoryNotFoundException(@base);
        }

        if (Digest(prepared) != previewed)
        {
            throw new ContractCorrectionOutdatedException(contract);
        }

        if (prepared.Correction.Corrected() == 0)
        {
            throw new ContractCorrectionEmptyException(contract);
        }
    }

    /// <summary>
    /// The pull request of an admitted correction, once the report of the checks of E1.10 on its candidate, awaited by the
    /// use case, finds no failure.
    /// </summary>
    public static PullRequestDelivery Delivery(PreparedCorrection prepared, DeliveryCandidate candidate, CheckReport report)
    {
        candidate.CheckedWith(new AwaitedChecks(report));
        return PullRequestDelivery.Of(BaseOf(prepared), new RevisedFile(prepared.Path, prepared.Revision), prepared.Description);
    }
}
