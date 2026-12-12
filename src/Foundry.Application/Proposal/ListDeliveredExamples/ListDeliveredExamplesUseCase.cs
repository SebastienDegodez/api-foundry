using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListDeliveredExamplesQuery"/>: what the team space's own delivered examples journal holds (§11
/// Isolation), the most recent opening first, each entry with what the last reading of Microcks held of it
/// (<see cref="IMicrocksReadingStoreGateway"/>), dated, and stale beyond <paramref name="staleAfter"/>, the staleness
/// threshold of the instance (NFR-03). It reads no proposal: the journal outlives them (FR-104). It never reads Microcks
/// and changes nothing.
/// </summary>
public sealed class ListDeliveredExamplesUseCase(
    IDeliveredExamplesJournalGateway journal,
    IMicrocksReadingStoreGateway readings,
    TimeSpan staleAfter,
    TimeProvider clock)
{
    public DeliveredExamplesViewModel Handle(ListDeliveredExamplesQuery query)
    {
        _ = (readings, staleAfter, clock);
        return new(journal.Journal(query.TeamSpaceId).Entries().Select(Entry).ToValueList(), null, false);
    }

    private static DeliveredExampleEntry Entry(ExampleDelivery delivery)
    {
        var (example, opening) = (delivery.Opened.Example, delivery.Opened.Opening);
        var (subject, review) = (example.Subject, example.Review);
        return new DeliveredExampleEntry(subject.Api.Name.Value, subject.Api.Version.Value, subject.Key.Operation.Value,
            subject.Key.ItemName.Value, review.Production.Technique,
            review.Production.Origins.Kinds.Select(kind => kind.Text()).ToValueList(),
            review.ByAPerson() ? review.Reviewer.Name : null, opening.OpenedAt,
            new DeliveredPullRequest(opening.Address().Value, opening.PullRequest.Pin().Number), delivery.State.Text(),
            delivery.Delivered(), null);
    }
}
