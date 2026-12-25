using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="AssignApiCommand"/> (A4.1, principle 7): for an administrator of the instance alone, asked before what they typed
/// is read. The space must be one Foundry knows and the API one of the catalogue they may be told of. The partners it is open to are
/// read while the journal records the decision, and must all have been confirmed (<see cref="ApiAssignments.Assign"/>). From the next
/// request on, the space alone owns the API, whatever its repositories tell; then the decision is published
/// (<see cref="ApiAssignmentDecided"/>).
/// </summary>
public sealed class AssignApiUseCase(
    IAssignmentJournalGateway journal, IAssignmentSources sources, TimeProvider clock, IUserAuthorization authorization, IDomainEventPublisher events)
{
    public async Task HandleAsync(AssignApiCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var asked = await KnownAsync(command, cancellationToken);
        var trace = new ApiAssignmentTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        var recorded = await journal.RecordAsync(
            command.Id, async (held, token) => held.Assign(asked, await sources.PartnersOfAsync(asked.Api, token), command.Read, trace), budget.Token);
        if (recorded is not null)
        {
            await events.PublishAsync(new ApiAssignmentDecided(asked.Api, asked.Space, Assigned: true, trace.Person, trace.At), budget.Token);
        }
    }

    private async Task<ApiAssignment> KnownAsync(AssignApiCommand command, CancellationToken cancellationToken)
    {
        var space = TeamSpaceId.IsTeamSpace(command.Space) ? new TeamSpaceId(command.Space!) : throw new AttachedSpaceUnknownException(command.Space ?? string.Empty);
        if (!await sources.KnowsAsync(space, cancellationToken))
        {
            throw new AttachedSpaceUnknownException(space.Value);
        }

        var held = (await sources.ApisAsync(authorization.TeamSpaces(), cancellationToken)).Apis.FirstOrDefault(one => one.Api.Name.Value == command.Api);
        return new ApiAssignment(held?.Api.Name ?? throw new AssignedApiUnknownException(command.Api ?? string.Empty), space);
    }
}
