using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ValidateApiClaimCommand"/> (A4.5, principle 7): for an administrator of the instance signed in to the web page. The one
/// thing recorded is the assignment of the API to the space of the claim, which closes every claim on it; it is then published as any other
/// (<see cref="ApiAssignmentDecided"/>). The partners the API is open to, who read it again from then on, are read while the decision is
/// recorded, and must all have been confirmed. A space Foundry no longer knows receives nothing.
/// </summary>
public sealed class ValidateApiClaimUseCase(
    IApiClaimJournalGateway journal, IApiClaimSources sources, TimeProvider clock, IUserAuthorization authorization, IDomainEventPublisher events)
{
    public async Task HandleAsync(ValidateApiClaimCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var trace = new ApiAssignmentTrace(ClaimingPerson.Of(sources), clock.GetUtcNow());
        var apis = await sources.ApisAsync(cancellationToken);
        var claim = (await journal.ReadAsync(cancellationToken)).WaitingAs(command.Claim, apis);
        var (api, space) = claim.Wanted;
        if (!await sources.KnowsAsync(space, cancellationToken))
        {
            throw new AttachedSpaceUnknownException(space.Value);
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.ValidateAsync(command.Id, async (claims, token) =>
            claims.Validate(claim, apis, new ConfirmedPartners(await sources.PartnersOfAsync(api, token), command.Read), trace), budget.Token);
        await events.PublishAsync(new ApiAssignmentDecided(api, space, Assigned: true, trace.Person, trace.At), budget.Token);
    }
}
