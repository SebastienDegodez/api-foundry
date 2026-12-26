using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="WithdrawApiAssignmentCommand"/> (A4.1, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. An API the catalogue holds no more is withdrawn all the same; one private to a team they are not in is refused as
/// one that is not assigned, so that its name is never told; once out of the catalogue, that team is the space it is assigned to. What becomes of the partners it
/// is open to must have been confirmed for each, read while the journal records the decision, with the repositories that tell whether the API is about to
/// have no owner (A4.2): while these cannot be read, nobody can tell what is lost and the withdrawal is refused. From the next request on, its repositories tell its owner again, if they do; then the decision is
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
        var recorded = await journal.RecordAsync(command.Id, async (held, token) =>
        {
            var lost = known.Lost((await sources.RepositoryOwnersAsync(token)).OwnerOf).Contains(api);
            return held.Withdraw(api, new PartnersOnceWithdrawn(await sources.PartnersOfAsync(api, token), lost), command.Read, trace);
        }, budget.Token);
        if (recorded is not null)
        {
            await events.PublishAsync(new ApiAssignmentDecided(api, recorded.Change.Subject.Space, Assigned: false, trace.Person, trace.At), budget.Token);
        }
    }
}
