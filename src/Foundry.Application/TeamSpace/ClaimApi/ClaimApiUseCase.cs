using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ClaimApiCommand"/> (A4.4): for a person signed in to the web page who may change the team space, since a claim commits
/// it: neither a reader nor who was given a single API. The API must have no owner; one private is refused as one that does not exist. Who
/// owns it is read while the claim is recorded, after the journals that close it, so that an owner it receives meanwhile closes the claim.
/// </summary>
public sealed class ClaimApiUseCase(IApiClaimJournalGateway journal, IApiClaimSources sources, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(ClaimApiCommand command, CancellationToken cancellationToken)
    {
        var (id, space, api) = command;
        var person = ClaimingPerson.Of(sources);
        authorization.RequireChange(space);
        var claim = new ApiClaim(id, new ApiAssignment(api, space));
        var trace = new ApiAssignmentTrace(person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(async (claims, token) => claims.Claim(claim, (await sources.ApisAsync(token)).SeenBy(authorization.TeamSpaces()), trace), budget.Token);
    }
}
