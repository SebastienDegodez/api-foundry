using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="WithdrawApiClaimCommand"/> (A4.4): for a person signed in to the web page, a claim that waits, of a team space they may
/// change; the same refusal for any other as for one that never was.
/// </summary>
public sealed class WithdrawApiClaimUseCase(IApiClaimJournalGateway journal, IApiClaimSources sources, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(WithdrawApiClaimCommand command, CancellationToken cancellationToken)
    {
        var trace = new ApiAssignmentTrace(ClaimingPerson.Of(sources), clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(async (claims, token) => claims.Withdraw(command.Claim, authorization.ChangeableTeamSpaces(), await sources.ApisAsync(token), trace), budget.Token);
    }
}
