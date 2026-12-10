using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListDeliveredExamplesQuery"/>: what the team space's own delivered examples journal holds (§11
/// Isolation), the most recent opening first. It reads no proposal: the journal outlives them (FR-104). It changes nothing.
/// </summary>
public sealed class ListDeliveredExamplesUseCase(IDeliveredExamplesJournalGateway journal)
{
    public DeliveredExamplesViewModel Handle(ListDeliveredExamplesQuery query) =>
        new(journal.Journal(query.TeamSpaceId).Entries().Select(Entry).ToValueList());

    private static DeliveredExampleEntry Entry(ExampleDelivery delivery)
    {
        var (example, opening) = (delivery.Opened.Example, delivery.Opened.Opening);
        var (subject, review) = (example.Subject, example.Review);
        return new DeliveredExampleEntry(subject.Api.Name.Value, subject.Api.Version.Value, subject.Key.Operation.Value,
            subject.Key.ItemName.Value, review.Production.Technique,
            review.Production.Origins.Kinds.Select(kind => kind.Text()).ToValueList(),
            review.ByAPerson() ? review.Reviewer.Name : null, opening.OpenedAt,
            new DeliveredPullRequest(opening.Address().Value, opening.PullRequest.Pin().Number), delivery.State.Text(),
            delivery.Delivered());
    }
}
