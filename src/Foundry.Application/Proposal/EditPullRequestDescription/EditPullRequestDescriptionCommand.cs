using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Command: a person rewrites the title and body of a proposal's pull request before approval (E1.10).</summary>
public sealed record EditPullRequestDescriptionCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId, string Title, string Body);
