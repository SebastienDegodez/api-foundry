using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ValidateOtherTeamClaimCommand"/> (A4.6, principle 4): for a person signed in to the web page who contributes to another
/// team space, belongs in no way to the one that claims and did not make the claim. What is recorded and published is what <see cref="ValidateApiClaimUseCase"/>
/// records and publishes. While the decision is recorded, so that nothing comes in between, are read again: the option, the other claims on
/// the API, the roles of the person and who outside the company would read the API again.
/// </summary>
public sealed class ValidateOtherTeamClaimUseCase(
    IApiClaimJournalGateway journal, IOtherTeamClaimSources sources, TimeProvider clock, IUserAuthorization authorization, IDomainEventPublisher events)
{
    public async Task HandleAsync(ValidateOtherTeamClaimCommand command, CancellationToken cancellationToken)
    {
        var trace = new ApiAssignmentTrace(ClaimingPerson.Of(sources), clock.GetUtcNow());
        var recognised = await sources.RecognisedSpacesAsync(cancellationToken);
        var apis = (await sources.ApisAsync(cancellationToken)).SeenBy(authorization.TeamSpaces());
        var claim = (await journal.ReadAsync(cancellationToken)).WaitingAs(command.Claim, apis);
        var (api, space) = claim.Wanted;
        if (!await sources.KnowsAsync(space, cancellationToken))
        {
            throw new AttachedSpaceUnknownException(space.Value);
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.ValidateAsync(command.Id, async (claims, token) =>
        {
            (await sources.OtherTeamValidationAsync(token)).RequireActive();
            var validator = ClaimValidators.Of(trace.Person, await sources.RightsNowAsync(token), recognised);
            var outside = await sources.ReadersOnceOwnedAsync([api], token);
            return OtherTeamClaims.Of(claims, validator).Validate(claim, apis, outside(api), trace);
        }, budget.Token);
        await events.PublishAsync(new ApiAssignmentDecided(api, space, Assigned: true, trace.Person, trace.At), budget.Token);
    }
}
