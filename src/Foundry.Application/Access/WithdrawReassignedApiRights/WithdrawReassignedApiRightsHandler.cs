using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Access;

/// <summary>
/// Reacts to <see cref="ApiAssignmentDecided"/> in Access (A4.1): a right given on one API to a space never follows the API to another
/// one, nor comes back with it unless someone gives it again. Assigned to a space, the API takes with it the rights every other space gave
/// on it; withdrawn from it, those this space gave, unless its repository still gives it the API. Each is withdrawn in the journal of
/// the rights, in the name of the administrator who decided. A journal that cannot be written fails the handler, which the publisher
/// logs: the right left there gives nothing on the API as long as another space owns it, but still lets the person decide on the proposals
/// the former space keeps about it.
/// </summary>
public sealed class WithdrawReassignedApiRightsHandler(IKeptApiRightsGateway kept, IApiRightJournalGateway journal, ISpaceApis apis) : IDomainEventHandler<ApiAssignmentDecided>
{
    public async Task HandleAsync(ApiAssignmentDecided domainEvent, CancellationToken cancellationToken)
    {
        if (!domainEvent.Assigned && await OwnsAsync(domainEvent.Space, domainEvent.Api, cancellationToken))
        {
            return;
        }

        var trace = new RoleTrace(domainEvent.Person, domainEvent.At);
        foreach (var rights in (await kept.ReadAllAsync(cancellationToken)).Where(given => given.Space == domainEvent.Space != domainEvent.Assigned))
        {
            foreach (var withdrawal in rights.WithdrawAllOn(domainEvent.Api, trace))
            {
                await journal.RecordAsync(rights.Space, new RoleDecisionId(Guid.NewGuid()), withdrawal, cancellationToken);
            }
        }
    }

    private async Task<bool> OwnsAsync(TeamSpaceId space, ApiName api, CancellationToken cancellationToken) =>
        (await apis.OwnedByAsync(space, [space], cancellationToken)).Contains(api);
}
