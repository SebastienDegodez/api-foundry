using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Proposal.ContractCorrections;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Proposal;

/// <summary>
/// Opens the pull request of a prepared correction, after an audit or to the traffic (E1.9, E1.15, E2.10, principle 1). A
/// contract read in Microcks is refused (<see cref="ContractNotInRepositoryException"/>, E2.4); the base is the repository
/// and branch the contract was read from, which the team space must allow (<see cref="ForgeRepositoryNotFoundException"/>,
/// §11 Isolation); the corrected text must be the one previewed, for that repository and branch
/// (<see cref="ContractCorrectionOutdatedException"/>) and change something (<see cref="ContractCorrectionEmptyException"/>);
/// then the forge opens it, once the checks of E1.10 find no failure (<c>DeliveryBlockedException</c>, P-I5). Once opened,
/// it is journaled in the name of the person who opened it, so that the overview lists it with the other deliveries
/// (E1.13).
/// </summary>
internal sealed class CorrectionPullRequests(
    ITeamRepositoryReads reads,
    IPullRequestForgeGateway forge,
    IDeliveryChecks checks,
    ContractChangeTrace trace)
{
    public OpenedPullRequest Open(TeamSpaceId teamSpaceId, PreparedCorrection prepared, string previewed, Reviewer author, ContractChange kind)
    {
        var contract = prepared.Correction.Contract;
        var @base = prepared.Correction.Branch ?? throw new ContractNotInRepositoryException(contract);
        if (!RepositoryReach.Allows(reads.SettingsOf(teamSpaceId), () => reads.BoundTo(teamSpaceId), @base.Repository))
        {
            throw new ForgeRepositoryNotFoundException(@base);
        }

        if (ContractCorrections.Digest(prepared) != previewed)
        {
            throw new ContractCorrectionOutdatedException(contract);
        }

        if (prepared.Correction.Corrected() == 0)
        {
            throw new ContractCorrectionEmptyException(contract);
        }

        prepared.Candidate().CheckedWith(checks);
        var opened = forge.Open(PullRequestDelivery.Of(@base, new RevisedFile(prepared.Path, prepared.Revision), prepared.Description));
        trace.Trace(teamSpaceId, author, new ChangedContract(kind, prepared.Path), opened);
        return opened;
    }
}
