using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port of Proposal (E2.10, E2.13): the minimal patch that brings one API's contract in line with its traffic, read from
/// Contract governance. Synchronous while the use cases that call it are. Its adapter, <c>GovernedUpdates</c> in
/// Infrastructure, calls the published query of Contract governance and translates its answer.
/// </summary>
public interface IContractTrafficUpdates
{
    ContractCorrectionDraft Update(TeamSpaceId teamSpaceId, ApiIdentity api);
}
