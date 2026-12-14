using Foundry.SharedKernel.Events;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Domain event (AGENTS.md section 6): a person corrected one value of an item, which then awaits a decision again. The
/// proposal returns it with the decision it journals; the use case publishes its application form after the commit.
/// </summary>
public sealed record ItemCorrected(ProposalItemDecided Decision, Correction Correction) : IDomainEvent;
