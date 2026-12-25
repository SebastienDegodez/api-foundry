using System.Collections.Concurrent;
using Foundry.Application.Shared;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The sources of names that do not read (FR-607): while one does not, the texts of every guide are withheld from every partner, so
/// the operator is told which one and why, once for each state: not again at the next pass, but again once it changes.
/// </summary>
internal sealed class UnreadSources(Action<string> tell)
{
    private readonly ConcurrentDictionary<string, string> told = new(StringComparer.Ordinal);

    /// <summary>This source does not read, for this reason.</summary>
    internal void Tell(string source, string reason)
    {
        if (told.TryGetValue(source, out var before) && before == reason)
        {
            return;
        }

        told[source] = reason;
        tell(Printable.Of($"The texts of the migration guides are withheld from every partner company while {source} cannot be read: {reason}"));
    }

    /// <summary>This source reads, or is not there.</summary>
    internal void Forget(string source) => told.TryRemove(source, out _);
}
