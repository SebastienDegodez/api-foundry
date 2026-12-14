using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The answers the AI gap filling resolved for a proposal, held in the memory of the replica for the few minutes between the
/// command that fills the gaps and the generation that reads them, both of one request. The request is served by one replica,
/// so nothing is shared: the answers of a proposal are never seen by another one. The store is bounded: it holds at most
/// <see cref="Capacity"/> proposals, drops the oldest beyond that, and holds none longer than <see cref="TimeToLive"/>. A read
/// changes nothing: an entry leaves only by the age or the size of the store.
/// </summary>
internal sealed class ProposalGapAnswers(TimeProvider clock, int capacity = ProposalGapAnswers.Capacity, TimeSpan? timeToLive = null)
    : IKeptGapAnswers, IGapAnswersOfProposal
{
    internal const int Capacity = 256;

    internal static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(5);

    private readonly Lock gate = new();
    private readonly TimeSpan lifetime = timeToLive ?? TimeToLive;
    private readonly OrderedDictionary<ProposalId, Kept> held = [];

    /// <summary>The number of proposals held, expired ones not yet dropped included.</summary>
    internal int Count
    {
        get
        {
            lock (gate)
            {
                return held.Count;
            }
        }
    }

    public ValueTask KeepAsync(ProposalId proposalId, IReadOnlyList<AnsweredGap> answers, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = clock.GetUtcNow();
        lock (gate)
        {
            held.Remove(proposalId);
            held[proposalId] = new Kept(answers, now);
            while (held.Count > 0 && (held.Count > capacity || now - held.GetAt(0).Value.At >= lifetime))
            {
                held.RemoveAt(0);
            }
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<AnsweredGap>> OfAsync(ProposalId proposalId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            return ValueTask.FromResult<IReadOnlyList<AnsweredGap>>(
                held.TryGetValue(proposalId, out var kept) && clock.GetUtcNow() - kept.At < lifetime ? kept.Answers : []);
        }
    }

    private readonly record struct Kept(IReadOnlyList<AnsweredGap> Answers, DateTimeOffset At);
}
