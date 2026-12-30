using System.Collections.Concurrent;
using Foundry.Application.Shared;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The sources that do not read and what they stop meanwhile, by default the texts of every contract and guide withheld from every partner and from anyone not signed in
/// (FR-607): the operator is told which one and why, once for each state: not again at the next pass, but again once it changes.
/// </summary>
internal sealed class UnreadSources(Action<string> tell, string stopped = UnreadSources.GuidesWithheld)
{
    private const string GuidesWithheld = "The texts of the contracts and of the migration guides are withheld from every partner company, and from anyone not signed in";

    private readonly ConcurrentDictionary<string, string> told = new(StringComparer.Ordinal);

    /// <summary>This source does not read, for this reason.</summary>
    internal void Tell(string source, string reason)
    {
        if (told.TryGetValue(source, out var before) && before == reason)
        {
            return;
        }

        told[source] = reason;
        tell(Printable.Of($"{stopped} while {source} cannot be read: {reason}"));
    }

    /// <summary>This source reads, or is not there.</summary>
    internal void Forget(string source) => told.TryRemove(source, out _);
}
