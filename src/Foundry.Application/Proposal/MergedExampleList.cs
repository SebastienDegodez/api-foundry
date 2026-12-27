using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The implementation of <see cref="IMergedExamples"/> (FR-102, FR-104, NFR-02): reads the delivered examples journal of every
/// team space and answers each example whose pull request merged, by its last merged delivery, whatever the team space; never
/// one of a pull request still open or closed without a merge. Names, codes and dates only: no value of an example. Public, not
/// a use case: it has no entry point, and the catalogue's adapters call it through the interface. Each example comes with its
/// last test, read in the last reading of Microcks kept for the team space whose merged delivery wins
/// (<see cref="IKeptMicrocksReadingsGateway"/>, EP-001-S13), joined by API version, operation and example name: none when
/// Microcks does not hold it, holds only a later version without it, or no test replayed it. It never reads Microcks.
/// </summary>
public sealed class MergedExampleList(IDeliveredExamplesJournalGateway journal, IKeptMicrocksReadingsGateway readings) : IMergedExamples
{
    public async ValueTask<MergedExampleFacts> MergedAsync(CancellationToken cancellationToken)
    {
        var lastTestOf = new Dictionary<MergedExample, LastTest?>();
        var whole = true;
        foreach (var team in await journal.TeamSpacesAsync(cancellationToken))
        {
            var reading = await readings.ReadAsync(team, cancellationToken);
            var delivered = await journal.JournalAsync(team, cancellationToken);
            whole &= delivered.ReadWhole;
            foreach (var merged in delivered.Merged())
            {
                lastTestOf[merged] = reading?.StateOf(merged.Opened.Example.Subject)?.LastTest;
            }
        }

        var deliveries = lastTestOf.Keys.ToLookup(merged => merged.Opened.Example.Subject);
        return new MergedExampleFacts(
            [.. MergedExample.LastOfEach(lastTestOf.Keys).Select(merged => ViewOf(merged, lastTestOf[merged]) with { DeliveredOnce = deliveries[merged.Opened.Example.Subject].Count() == 1 })],
            whole);
    }

    private static MergedExampleFact ViewOf(MergedExample merged, LastTest? lastTest)
    {
        var (subject, review) = (merged.Opened.Example.Subject, merged.Opened.Example.Review);
        return new MergedExampleFact(
            subject.Api, subject.Key.Operation.Value, subject.Key.ItemName.Value, review.Production.Technique, review.Production.Status,
            review.Production.Origins.Kinds.Select(kind => kind.Text()).ToValueList(),
            review.ByAPerson() ? review.Reviewer.Name : null, review.Acceptance.At, merged.MergedAt)
        {
            LastTest = lastTest is { } test ? new LastTestFact(test.Outcome.Text(), test.At) : null,
        };
    }
}
