using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListMergedExamplesQuery"/> (FR-102, FR-104), published to the catalogue: reads the delivered examples
/// journal of every team space and answers each example whose pull request merged, by its last merged delivery, whatever
/// the team space; never one of a pull request still open or closed without a merge. Names, codes and dates only: no value
/// of an example (NFR-02).
/// </summary>
public sealed class ListMergedExamplesUseCase(IDeliveredExamplesJournalGateway journal)
{
    public IReadOnlyList<MergedExampleViewModel> Handle(ListMergedExamplesQuery query) =>
    [
        .. MergedExample.LastOfEach(journal.TeamSpaces().SelectMany(team => journal.Journal(team).Merged())).Select(ViewOf),
    ];

    private static MergedExampleViewModel ViewOf(MergedExample merged)
    {
        var (subject, review) = (merged.Opened.Example.Subject, merged.Opened.Example.Review);
        return new MergedExampleViewModel(
            subject.Api, subject.Key.Operation.Value, subject.Key.ItemName.Value, review.Production.Technique, review.Production.Status,
            review.Production.Origins.Kinds.Select(kind => kind.Text()).ToValueList(),
            review.ByAPerson() ? review.Reviewer.Name : null, review.Acceptance.At, merged.MergedAt);
    }
}
