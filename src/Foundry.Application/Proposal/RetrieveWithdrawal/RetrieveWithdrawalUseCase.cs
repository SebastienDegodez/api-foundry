using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RetrieveWithdrawalQuery"/> (E4.3): the identifier of the withdrawal proposal when the cancellation
/// committed one, or nothing when the proposal was not yet approved and no withdrawal was made. It changes nothing.
/// </summary>
public sealed class RetrieveWithdrawalUseCase(IProposalRepository proposals)
{
    public async Task<ProposalId?> HandleAsync(RetrieveWithdrawalQuery query, CancellationToken cancellationToken) =>
        await proposals.FindAsync(query.WithdrawalId, query.TeamSpaceId, cancellationToken) is null ? null : query.WithdrawalId;
}
