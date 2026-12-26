using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DecideApiRecetteCommand"/> (FR-502): the caller must manage the API for a team that owns it in the catalogue
/// the last pass kept, else <see cref="ApiManagementMissingException"/> for a member of that team and
/// <see cref="RecetteReservedToOwnerTeamException"/> for anyone else; the address must be one a secret may be sent to
/// (<see cref="RecetteAddress"/>), else <see cref="RecetteAddressRefusedException"/>. Foundry keeps it and never calls it: the
/// command line of each person does. The address in force again, or the withdrawal of none, records nothing; any other decision
/// appends one, by the person for their first owner team, dated by the clock. An address a former owner team declared is not in
/// force (<see cref="RecetteDecisions.InForce"/>): the new one declares it as a first one, even the same.
/// </summary>
public sealed class DecideApiRecetteUseCase(IKeptCatalogueGateway catalogue, IRecetteJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecideApiRecetteCommand command, CancellationToken cancellationToken)
    {
        var (id, api, written, person) = command;
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        if (kept?.Entries.Named(api) is not { } entry || OwnerTeamRight.ToManage(api, kept, authorization).DecidingTeam() is not { } team)
        {
            throw new RecetteReservedToOwnerTeamException(api);
        }

        var address = written is null ? null : RecetteAddress.Of(written);
        var decisions = await journal.ReadAsync(api, cancellationToken);
        if (decisions.Decide(entry.Import.Owner, address, new RecetteTrace(new RecetteDecider(person, team), clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(api, id, decision, budget.Token);
    }
}
