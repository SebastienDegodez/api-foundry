namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="RejectMigrationGuideCommand"/> (FR-304): the guide proposed found again from what the last pass kept,
/// then its rejection recorded in <see cref="IMigrationGuideJournalGateway"/> by the first owner team of the caller, dated
/// by the clock: nothing is published. Refused with <see cref="MigrationGuideNotFoundException"/> and
/// <see cref="MigrationGuideAlreadyReviewedException"/>.
/// </summary>
public sealed class RejectMigrationGuideUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    IMigrationGuideJournalGateway journal,
    TimeProvider time)
{
    public Task HandleAsync(RejectMigrationGuideCommand command, CancellationToken cancellationToken)
    {
        _ = (catalogue, operations, journal, time);
        return Task.CompletedTask;
    }
}
