using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The team spaces the state of the instance keeps something under, whatever it is and whichever store wrote it: proposals,
/// decisions, examples, audits, calls, counts, memory. Every store lays its state out by team space, so the layout alone tells
/// them, identifiers only, never what is kept: asking each store in turn would miss the next one.
/// </summary>
internal interface IStateSpaces
{
    /// <summary>These team spaces, each once; fails when the state cannot be listed, since a space must not be taken for a free one.</summary>
    Task<IReadOnlyList<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken);
}
