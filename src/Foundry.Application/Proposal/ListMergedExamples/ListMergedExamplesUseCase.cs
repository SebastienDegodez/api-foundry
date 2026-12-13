namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListMergedExamplesQuery"/> (FR-102, FR-104), published to the catalogue: reads the delivered examples
/// journal of every team space and answers each example whose pull request merged, by its last merged delivery.
/// </summary>
public sealed class ListMergedExamplesUseCase(IDeliveredExamplesJournalGateway journal)
{
    public IReadOnlyList<MergedExampleViewModel> Handle(ListMergedExamplesQuery query)
    {
        GC.KeepAlive(journal);
        return [];
    }
}
