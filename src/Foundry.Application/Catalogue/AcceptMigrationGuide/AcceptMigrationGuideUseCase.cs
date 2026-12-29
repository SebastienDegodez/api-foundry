using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="AcceptMigrationGuideCommand"/> (FR-304): the guide proposed computed again from what the last pass
/// kept, then its review recorded in <see cref="IMigrationGuideJournalGateway"/>, the explanation and the calls accepted,
/// by the first owner team of the caller, dated by the clock. Refused with <see cref="MigrationGuideNotFoundException"/>
/// and <see cref="MigrationGuideAlreadyReviewedException"/>.
/// An agent reviews no guide (<see cref="IUserAuthorization.RequireReviewer"/>, A6.8).
/// </summary>
public sealed class AcceptMigrationGuideUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    IMigrationGuideJournalGateway journal,
    TimeProvider time,
    IUserAuthorization authorization)
{
    public async Task HandleAsync(AcceptMigrationGuideCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireReviewer();
        var proposed = await MigrationGuideSources.ProposedAsync(catalogue, operations, command.Api, authorization.ChangeableTeamSpaces(command.Api), cancellationToken);
        var guide = await MigrationGuideReviewing.UnreviewedAsync(proposed, journal, command.Api, command.Guide, cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Api, new MigrationGuideReview(guide.Id, new GuideVerdict(
            new GuideReviewer(proposed.Team!, time.GetUtcNow()), new PublishedGuide(command.Explanation, guide.Calls))), budget.Token);
    }
}
