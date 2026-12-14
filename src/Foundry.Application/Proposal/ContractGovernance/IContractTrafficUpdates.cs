using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E2.10, E2.13): the minimal patch that brings one API's contract in line with its traffic, read from
/// Contract governance. The async twin is the one an async use case awaits; the synchronous member stays for the callers
/// that are synchronous. Its adapter, <c>GovernedUpdates</c> in
/// Infrastructure, calls the published query of Contract governance and translates its answer.
/// </summary>
public interface IContractTrafficUpdates
{
    ContractCorrectionDraft Update(TeamSpaceId teamSpaceId, ApiIdentity api);

    /// <summary>The async twin of <see cref="Update"/>: the same draft, the same refusals.</summary>
    ValueTask<ContractCorrectionDraft> UpdateAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken);
}
