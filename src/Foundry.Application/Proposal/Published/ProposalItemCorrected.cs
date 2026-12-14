using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal.Published;

/// <summary>
/// Published event (E4.2): a person corrected one value of an item of a proposal of a team space; the team memory of Team
/// context learns the value written. It carries identifiers, text and a shared kernel identifier only.
/// </summary>
public sealed record ProposalItemCorrected(TeamSpaceId TeamSpaceId, string Proposal, string Path, string Value, string Author) : IDomainEvent;
