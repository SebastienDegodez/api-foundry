using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Command: the explicit rule of the team accepts, without a person, the items of a proposal just submitted that reach
/// its threshold (E4.3, E1.13).
/// </summary>
public sealed record AcceptAutomaticallyCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
