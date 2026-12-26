using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="WithdrawApiAssignmentCommand"/> (A4.1, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. An API the catalogue holds no more is withdrawn all the same; one private to a team they are not in is refused as
/// one that is not assigned, so that its name is never told; once out of the catalogue, that team is the space it is assigned to. The partners it is open to must all have been confirmed, read while the
/// journal records the decision; the refusal says that they lose their access when the API is about to have no owner (A4.2). From the next request on, its repositories tell its owner again, if they do; then the decision is
/// published (<see cref="ApiAssignmentDecided"/>).
/// </summary>
public sealed class WithdrawApiAssignmentUseCase(
    IAssignmentJournalGateway journal, IAssignmentSources sources, TimeProvider clock, IUserAuthorization authorization, IDomainEventPublisher events)
{
    public async Task HandleAsync(WithdrawApiAssignmentCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var api = new ApiName(command.Api ?? string.Empty);
        var teams = authorization.TeamSpaces();
        var known = await sources.ApisAsync(teams, cancellationToken);
        if (known.Hidden.Contains(api) || (await journal.ReadAsync(cancellationToken)).Withheld(known.Gone, teams).Contains(api))
        {
            throw new ApiNotAssignedException(api);
        }

        var trace = new ApiAssignmentTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        var last = known.Apis.Any(one => one.Api.Name == api && one.OwnerlessOnceWithdrawn);
        var recorded = await journal.RecordAsync(command.Id, async (held, token) =>
        {
            var partners = await sources.PartnersOfAsync(api, token);
            return last ? held.WithdrawFromItsLastTeam(api, partners, command.Read, trace) : held.Withdraw(api, partners, command.Read, trace);
        }, budget.Token);
        if (recorded is not null)
        {
            await events.PublishAsync(new ApiAssignmentDecided(api, recorded.Change.Subject.Space, Assigned: false, trace.Person, trace.At), budget.Token);
        }
    }
}
