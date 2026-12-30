using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ChooseApiVisibilityCommand"/> (A5.2, principle 7): an agent must have been given the API to administer
/// (<see cref="IUserAuthorization.RequireGivenToAdminister"/>); the caller must manage the API for a team that
/// owns it in the catalogue the last pass kept, else <see cref="ApiManagementMissingException"/> for a member of that team and
/// <see cref="VisibilityReservedToOwnerTeamException"/> for anyone else; making it public exposes it
/// to the whole Internet, so the caller must also administer the instance (<see cref="IUserAuthorization.RequireAdministrator"/>).
/// The visibility in force again records nothing; any other one appends one decision, by the person for their first owner
/// team, dated by the clock.
/// </summary>
public sealed class ChooseApiVisibilityUseCase(IKeptCatalogueGateway catalogue, IApiVisibilityJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(ChooseApiVisibilityCommand command, CancellationToken cancellationToken)
    {
        var (id, api, visibility, person) = command;
        authorization.RequireGivenToAdminister(api);
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        var team = OwnerTeamRight.ToManage(api, kept, authorization).DecidingTeam() ?? throw new VisibilityReservedToOwnerTeamException(api);
        if (visibility == ApiVisibility.Public)
        {
            authorization.RequireAdministrator();
        }

        var decisions = await journal.ReadAsync(api, cancellationToken);
        if (decisions.Decide(visibility, new VisibilityTrace(new VisibilityDecider(person, team), clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(api, id, decision, budget.Token);
    }
}
