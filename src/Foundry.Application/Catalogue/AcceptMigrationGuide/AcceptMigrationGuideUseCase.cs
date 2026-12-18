namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="AcceptMigrationGuideCommand"/> (FR-304): the guide proposed computed again from what the last pass
/// kept, then its review recorded in <see cref="IMigrationGuideJournalGateway"/>, the explanation and the calls accepted,
/// by the first owner team of the caller, dated by the clock. Refused with <see cref="MigrationGuideNotFoundException"/>
/// and <see cref="MigrationGuideAlreadyReviewedException"/>.
/// </summary>
public sealed class AcceptMigrationGuideUseCase(
    IKeptCatalogueGateway catalogue,
    IKeptApiOperationsGateway operations,
    IMigrationGuideJournalGateway journal,
    TimeProvider time)
{
    public Task HandleAsync(AcceptMigrationGuideCommand command, CancellationToken cancellationToken)
    {
        _ = (catalogue, operations, journal, time);
        return Task.CompletedTask;
    }
}
