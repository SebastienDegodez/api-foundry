using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The implementation of <see cref="IMergedExamples"/> (FR-102, FR-104, NFR-02): reads the delivered examples journal of every
/// team space and answers each example whose pull request merged, by its last merged delivery, whatever the team space; never
/// one of a pull request still open or closed without a merge. Names, codes and dates only: no value of an example. Public, not
/// a use case: it has no entry point, and the catalogue's adapters call it through the interface. Each example comes with its
/// last test, read in the last reading of Microcks kept for its team space (<see cref="IKeptMicrocksReadingsGateway"/>,
/// EP-001-S13).
/// </summary>
public sealed class MergedExampleList(IDeliveredExamplesJournalGateway journal, IKeptMicrocksReadingsGateway readings) : IMergedExamples
{
    private readonly IKeptMicrocksReadingsGateway readings = readings;

    public async ValueTask<IReadOnlyList<MergedExampleFact>> MergedAsync(CancellationToken cancellationToken)
    {
        var merged = new List<MergedExample>();
        foreach (var team in await journal.TeamSpacesAsync(cancellationToken))
        {
            merged.AddRange((await journal.JournalAsync(team, cancellationToken)).Merged());
        }

        return [.. MergedExample.LastOfEach(merged).Select(ViewOf)];
    }

    private static MergedExampleFact ViewOf(MergedExample merged)
    {
        var (subject, review) = (merged.Opened.Example.Subject, merged.Opened.Example.Review);
        return new MergedExampleFact(
            subject.Api, subject.Key.Operation.Value, subject.Key.ItemName.Value, review.Production.Technique, review.Production.Status,
            review.Production.Origins.Kinds.Select(kind => kind.Text()).ToValueList(),
            review.ByAPerson() ? review.Reviewer.Name : null, review.Acceptance.At, merged.MergedAt);
    }
}
