using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E2.10, E2.13): the minimal patch that brings one API's contract in line with its traffic, read from
/// Contract governance. Its adapter, <c>GovernedUpdates</c> in
/// Infrastructure, calls the published query of Contract governance and translates its answer.
/// </summary>
public interface IContractTrafficUpdates
{
    /// <summary>Refuses what the departures of the API refuse (no divergence seen, no longer found, Microcks unavailable).</summary>
    ValueTask<ContractCorrectionDraft> UpdateAsync(TeamSpaceId teamSpaceId, ApiIdentity api, CancellationToken cancellationToken);
}
