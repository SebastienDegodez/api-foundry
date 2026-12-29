using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiCalendarQuery"/> (FR-305, NFR-03): from the most recent comparison the last pass kept of the
/// API, the new version and since when the passes saw it on the mock, none while Microcks does not hold it; the old version
/// and the date until which it is served, as the last announcement of its owner team set it, with the team and the instant;
/// the owner team the caller manages the API for, who may change the date; the date of the last pass, « ancienne » beyond the staleness
/// threshold. No version without comparison. Reading never reads Microcks.
/// </summary>
public sealed class ReadApiCalendarUseCase(IKeptCatalogueGateway catalogue, IKeptServiceEndsGateway journal, StalenessThreshold threshold, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task<ApiCalendarViewModel> HandleAsync(ReadApiCalendarQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireGivenToAdminister(query.Api);
        var (kept, comparison) = await CalendarSources.ReadAsync(catalogue, query.Api, authorization.TeamSpaces(), cancellationToken);
        var verification = kept?.VerificationAt(clock.GetUtcNow()) ?? CatalogueVerification.None;
        var management = OwnerTeamRight.ToManage(query.Api, kept, authorization);
        var panel = new ApiCalendarViewModel(management.Team?.Value, null, null)
        {
            MissingRightIn = management.MissingIn?.Value,
            VerifiedAt = verification.At,
            Stale = verification.IsStaleUnder(threshold),
        };
        if (comparison is null)
        {
            return panel;
        }

        var versions = comparison.Versions();
        var announced = (await journal.ReadAsync(query.Api, cancellationToken)).Current(versions.Current);
        return panel with
        {
            NewVersion = new NewVersionViewModel(versions.Proposed.Value, kept!.AvailableSince(comparison)),
            OldVersion = new OldVersionViewModel(versions.Current.Value, announced?.Until, announced?.Team.Value, announced?.At),
        };
    }
}
