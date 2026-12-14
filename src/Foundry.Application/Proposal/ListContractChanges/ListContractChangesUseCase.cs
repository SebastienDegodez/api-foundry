namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListContractChangesQuery"/>: what the team space's own journal holds, most recent first, by the
/// time each was opened and not by the order the journal kept them in (§11 Isolation). It changes nothing.
/// </summary>
public sealed class ListContractChangesUseCase(IContractChangeJournalGateway journal)
{
    public async Task<ContractChangeHistoryViewModel> HandleAsync(ListContractChangesQuery query, CancellationToken cancellationToken) =>
        new(new((await journal.DeliveriesAsync(query.TeamSpaceId, cancellationToken)).OrderByDescending(delivered => delivered.Delivered.Stamp.DecidedAt)));
}
