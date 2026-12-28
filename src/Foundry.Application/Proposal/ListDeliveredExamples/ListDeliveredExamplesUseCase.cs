using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListDeliveredExamplesQuery"/>: what the team space's own delivered examples journal holds (§11
/// Isolation), the most recent opening first, each entry with what the last reading of Microcks held of it
/// (<see cref="IKeptMicrocksReadingsGateway"/>), dated, and stale beyond <paramref name="staleAfter"/>, the staleness
/// threshold of the instance (NFR-03). It reads no proposal: the journal outlives them (FR-104). It never reads Microcks
/// and changes nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListDeliveredExamplesUseCase(
    IKeptDeliveredExamplesGateway journal,
    IKeptMicrocksReadingsGateway readings,
    TimeSpan staleAfter,
    TimeProvider clock,
    IUserAuthorization user)
{
    public async Task<DeliveredExamplesViewModel> HandleAsync(ListDeliveredExamplesQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var reading = await readings.ReadAsync(query.TeamSpaceId, cancellationToken);
        return new((await journal.JournalAsync(query.TeamSpaceId, cancellationToken)).Entries().Select(delivery => Entry(delivery, reading)).ToValueList(),
            reading?.ReadAt, reading?.IsStaleAt(clock.GetUtcNow(), staleAfter) ?? false);
    }

    private static DeliveredExampleEntry Entry(ExampleDelivery delivery, MicrocksReading? reading)
    {
        var (example, opening) = (delivery.Opened.Example, delivery.Opened.Opening);
        var (subject, review) = (example.Subject, example.Review);
        return new DeliveredExampleEntry(subject.Api.Name.Value, subject.Api.Version.Value, subject.Key.Operation.Value,
            subject.Key.ItemName.Value, review.Production.Technique,
            review.Production.Origins.Kinds.Select(kind => kind.Text()).ToValueList(),
            review.ByAPerson() ? review.Reviewer.Name : null, opening.OpenedAt,
            new DeliveredPullRequest(opening.Address().Value, opening.PullRequest.Pin().Number), delivery.State.Text(),
            delivery.Delivered(), reading?.StateOf(subject) is { } held ? Microcks(held) : null);
    }

    private static ExampleInMicrocksViewModel Microcks(ExampleInMicrocks held) => new(held.Import.Kind.Text(),
        held.LastTest is { } test ? new LastTestViewModel(test.Outcome.Text(), test.At) : null, held.Import.LaterVersion?.Value);
}
