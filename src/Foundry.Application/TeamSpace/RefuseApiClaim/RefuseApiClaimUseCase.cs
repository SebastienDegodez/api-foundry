using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RefuseApiClaimCommand"/> (A4.5, principle 7): for an administrator of the instance signed in to the web page. The API
/// stays as it is; the team space reads who refused, and may claim again.
/// </summary>
public sealed class RefuseApiClaimUseCase(IApiClaimJournalGateway journal, IApiClaimSources sources, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RefuseApiClaimCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var trace = new ApiAssignmentTrace(ClaimingPerson.Of(sources), clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(async (claims, token) => claims.Refuse(command.Claim, await sources.ApisAsync(token), trace), budget.Token);
    }
}
