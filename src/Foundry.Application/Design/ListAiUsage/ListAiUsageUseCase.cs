using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the AI usage (§11 Audit, §11 Isolation): the journal of each team space read apart, one call at a time, and only
/// its calls since the query's time; they are counted by provider, in the order of each provider's first call, and only the
/// <see cref="Latest"/> latest are held, listed newest first. Whatever the journals hold, the reading keeps no more than
/// these counts and these calls. A journal that cannot be read whole is named unreadable and none of its calls counts; the
/// others are still read. Journals that cannot be listed give no usage, said so, never an error. For the administrator only:
/// any other user is refused with <see cref="NotAnAdministratorException"/>.
/// </summary>
public sealed class ListAiUsageUseCase(IKeptAiUsageGateway journal, IUserAuthorization authorization)
{
    internal const int Latest = 50;

    private static readonly IComparer<AiCallEntry> OldestFirst = Comparer<AiCallEntry>.Create((left, right) => left.At.CompareTo(right.At));

    public async ValueTask<AiUsageViewModel> ListAsync(ListAiUsageQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        IReadOnlyList<TeamSpaceId> spaces;
        try
        {
            spaces = await journal.TeamSpacesAsync(cancellationToken);
        }
        // Stryker disable once Logical : the pass-through of a host stop or an exhausted memory, which no test provokes
        catch (Exception unlisted) when (unlisted is not OperationCanceledException and not OutOfMemoryException)
        {
            return AiUsageViewModel.Unlisted();
        }

        var tally = new Tally();
        List<TeamSpaceId> unreadable = [];
        foreach (var space in spaces)
        {
            var read = new Tally();
            if (await WholeAsync(space, query, read, cancellationToken))
            {
                tally.Add(read);
            }
            else
            {
                unreadable.Add(space);
            }
        }

        return new AiUsageViewModel(tally.Providers(), tally.LatestCalls(), [.. unreadable]);
    }

    /// <summary>Whether the space's journal was read whole into this tally.</summary>
    private async ValueTask<bool> WholeAsync(TeamSpaceId space, ListAiUsageQuery query, Tally read, CancellationToken cancellationToken)
    {
        try
        {
            return await journal.ReadAsync(space, query.Since, read.Count, cancellationToken);
        }
        catch (Exception unread) when (unread is not OperationCanceledException and not OutOfMemoryException)
        {
            return false;
        }
    }

    /// <summary>The calls read so far: a count and a first call per provider, the latest.</summary>
    private sealed class Tally
    {
        private readonly Dictionary<AiProvider, CallCount> counts = [];
        private readonly PriorityQueue<AiCallEntry, AiCallEntry> latest = new(OldestFirst);

        public void Count(AiCallEntry entry)
        {
            var provider = entry.Call.Provider;
            counts[provider] = counts.TryGetValue(provider, out var count) ? count.With(entry.At) : CallCount.Of(entry.At);
            Keep(entry);
        }

        /// <summary>The calls of another tally, a journal read whole, counted here too.</summary>
        public void Add(Tally read)
        {
            foreach (var (provider, count) in read.counts)
            {
                counts[provider] = counts.TryGetValue(provider, out var known) ? known.Plus(count) : count;
            }

            foreach (var (entry, _) in read.latest.UnorderedItems)
            {
                Keep(entry);
            }
        }

        public ValueList<ProviderCalls> Providers() =>
            [.. counts.OrderBy(count => count.Value.First).ThenBy(count => count.Key.Identifier, StringComparer.Ordinal)
                .Select(count => new ProviderCalls(count.Key, count.Value.Calls))];

        public ValueList<AiCallEntry> LatestCalls() => [.. latest.UnorderedItems.Select(item => item.Element).OrderByDescending(entry => entry.At)];

        private void Keep(AiCallEntry entry)
        {
            latest.Enqueue(entry, entry);
            if (latest.Count > Latest)
            {
                latest.Dequeue();
            }
        }
    }

    /// <summary>The calls of one provider and the time of its first. Immutable: a call more is another count.</summary>
    private sealed record CallCount(DateTimeOffset First, long Calls)
    {
        /// <summary>The count of a first call at this time.</summary>
        public static CallCount Of(DateTimeOffset at) => new(at, 1);

        /// <summary>This count with one call more at this time.</summary>
        public CallCount With(DateTimeOffset at) => Plus(Of(at));

        public CallCount Plus(CallCount other) => new(new[] { other.First, First }.Min(), Calls + other.Calls);
    }
}
