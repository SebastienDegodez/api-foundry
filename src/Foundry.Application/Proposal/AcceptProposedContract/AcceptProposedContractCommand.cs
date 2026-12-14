using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person of the team space accepts a proposed contract (FR-107, E1.13).</summary>
public sealed record AcceptProposedContractCommand(TeamSpaceId TeamSpaceId, ProposedContractId Id, Reviewer Reviewer);
