using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ValidateOtherTeamClaimCommand"/> (A4.6, principle 4): for a person signed in to the web page who contributes to another
/// team space and belongs in no way to the one that claims. What is recorded and published is what <see cref="ValidateApiClaimUseCase"/>
/// records and publishes. While the decision is recorded, so that nothing comes in between, are read again: the option, the other claims on
/// the API and the partners it is open to, whom an administrator of the instance alone may read.
/// </summary>
public sealed class ValidateOtherTeamClaimUseCase(
    IApiClaimJournalGateway journal, IOtherTeamClaimSources sources, TimeProvider clock, IUserAuthorization authorization, IDomainEventPublisher events)
{
    public async Task HandleAsync(ValidateOtherTeamClaimCommand command, CancellationToken cancellationToken)
    {
        var trace = new ApiAssignmentTrace(ClaimingPerson.Of(sources), clock.GetUtcNow());
        var validator = ClaimValidators.Of(authorization);
        var apis = (await sources.ApisAsync(cancellationToken)).SeenBy(validator.Spaces);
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
            return OtherTeamClaims.Of(claims, validator).Validate(claim, apis, await sources.PartnersOfAsync(api, token), trace);
        }, budget.Token);
        await events.PublishAsync(new ApiAssignmentDecided(api, space, Assigned: true, trace.Person, trace.At), budget.Token);
    }
}
