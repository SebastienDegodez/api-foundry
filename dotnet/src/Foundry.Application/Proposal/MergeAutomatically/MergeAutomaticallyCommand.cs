using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: the team's rule of automatic merge tries again the merge of the pull request of a proposal, while it awaits the forge (E4.3).</summary>
public sealed record MergeAutomaticallyCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId);
