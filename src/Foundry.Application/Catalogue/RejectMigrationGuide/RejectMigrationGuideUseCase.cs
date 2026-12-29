using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="RejectMigrationGuideCommand"/> (FR-304): the guide proposed found again from what the last pass kept,
/// then its rejection recorded in <see cref="IMigrationGuideJournalGateway"/> by the first owner team of the caller, dated
/// by the clock: nothing is published. Refused with <see cref="MigrationGuideNotFoundException"/> and
/// <see cref="MigrationGuideAlreadyReviewedException"/>.
/// An agent reviews no guide (<see cref="IUserAuthorization.RequireReviewer"/>, A6.8).
/// </summary>
public sealed class RejectMigrationGuideUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    IMigrationGuideJournalGateway journal,
    TimeProvider time,
    IUserAuthorization authorization)
{
    public async Task HandleAsync(RejectMigrationGuideCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireReviewer();
        var proposed = await MigrationGuideSources.ProposedAsync(catalogue, operations, command.Api, authorization.ChangeableTeamSpaces(command.Api), cancellationToken);
        var guide = await MigrationGuideReviewing.UnreviewedAsync(proposed, journal, command.Api, command.Guide, cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Api, new MigrationGuideReview(guide.Id, new GuideVerdict(new GuideReviewer(proposed.Team!, time.GetUtcNow()), null)), budget.Token);
    }
}
