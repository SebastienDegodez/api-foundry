using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Reacts to <see cref="ProposalItemCorrected"/> in Team context (E4.2, PRD H1): the corrected value is one more confirmation
/// of its field in the team space's memory journal (<c>LearnedValueConfirmed</c>). A correction that teaches nothing (a
/// credential field, a masked or secret value, a structure, a path or value out of bounds) or a value the team discarded
/// appends nothing. A journal that cannot be written fails the handler, which the publisher logs; the correction stays.
/// </summary>
public sealed class RememberProposalCorrectionHandler(IMemoryJournalGateway journal) : IDomainEventHandler<ProposalItemCorrected>
{
    public async Task HandleAsync(ProposalItemCorrected domainEvent, CancellationToken cancellationToken)
    {
        var learned = LearnedValue.Corrected(domainEvent.Path, domainEvent.Value);
        var confirmed = learned is null ? null : (await journal.MemoryAsync(domainEvent.TeamSpaceId, cancellationToken)).Confirm(learned, domainEvent.Proposal);
        if (confirmed is not null)
        {
            await journal.RecordAsync(domainEvent.TeamSpaceId, confirmed, domainEvent.Author, cancellationToken);
        }
    }
}
