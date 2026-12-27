using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DecideOtherTeamValidationCommand"/> (A4.7, principle 7): for an administrator of the instance signed in to the web page.
/// What already holds records nothing.
/// </summary>
public sealed class DecideOtherTeamValidationUseCase(IOtherTeamValidationJournalGateway journal, IPersonAtTheWebPage person, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecideOtherTeamValidationCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var trace = new ApiAssignmentTrace(person.Name() ?? throw new ClaimNeedsAPersonException(), clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held => held.Decide(command.Active, trace), budget.Token);
    }
}
