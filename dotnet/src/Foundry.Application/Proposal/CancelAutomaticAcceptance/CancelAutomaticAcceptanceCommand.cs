using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: a person cancels the automatic acceptance of one item (E4.3, PRD §11 Audit); the entry point gives the
/// identifier of the withdrawal proposal, used only when the proposal was already approved.
/// </summary>
public sealed record CancelAutomaticAcceptanceCommand(
    ProposalId ProposalId,
    TeamSpaceId TeamSpaceId,
    ReviewItemKey Key,
    Reviewer Reviewer,
    ProposalId WithdrawalId);
