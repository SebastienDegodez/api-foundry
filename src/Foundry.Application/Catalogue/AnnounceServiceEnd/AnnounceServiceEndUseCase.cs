using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="AnnounceServiceEndCommand"/> (FR-305, Q2, Q4): an agent must have been given the API to administer
/// (<see cref="IUserAuthorization.RequireGivenToAdminister"/>); the version must be the version in force of the most
/// recent comparison the last pass kept of the API, else <see cref="ServiceEndVersionUnknownException"/>; the caller must
/// manage the API for a team that owns it, else <see cref="ApiManagementMissingException"/> for a member of that team and
/// <see cref="ServiceEndReservedToOwnerTeamException"/> for anyone else; the journal of the
/// calendar decides on the date (<see cref="ServiceEndAnnouncements.Judge"/>): refused with
/// <see cref="ServiceEndPassedException"/> or <see cref="ServiceEndInThePastException"/>, nothing recorded for the date in
/// force, otherwise one entry appended, by the first owner team of the caller, dated by the clock.
/// </summary>
public sealed class AnnounceServiceEndUseCase(IKeptCatalogueGateway catalogue, IServiceEndJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AnnounceServiceEndCommand command, CancellationToken cancellationToken)
    {
        var (id, api, end) = command;
        authorization.RequireGivenToAdminister(api);
        var calendar = await CalendarSources.ReadAsync(catalogue, api, authorization.TeamSpaces(), cancellationToken);
        var right = OwnerTeamRight.ToManage(api, calendar.Kept, authorization);
        if (calendar.OldVersion != end.Version)
        {
            throw new ServiceEndVersionUnknownException(api, end.Version);
        }

        var team = right.DecidingTeam() ?? throw new ServiceEndReservedToOwnerTeamException(api);
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var announcements = await journal.ReadAsync(api, cancellationToken);
        var verdict = announcements.Judge(end, today);
        RefuseUnless(verdict, end, today, announcements);
        if (verdict == ServiceEndVerdict.Unchanged)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(api, id, announcements.Announce(end, new AnnouncementTrace(team, now)), budget.Token);
    }

    private static void RefuseUnless(ServiceEndVerdict verdict, ServiceEnd end, DateOnly today, ServiceEndAnnouncements announcements)
    {
        if (verdict == ServiceEndVerdict.Passed)
        {
            throw new ServiceEndPassedException(end.Version, announcements.Until(end.Version)!.Value);
        }

        if (verdict == ServiceEndVerdict.InThePast)
        {
            throw new ServiceEndInThePastException(end.Until, today);
        }
    }
}
