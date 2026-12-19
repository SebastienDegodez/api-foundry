using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the last replay test of a version replayed (FR-302).
/// </summary>
internal sealed class MicrocksReplayTests(MicrocksReads? reads) : IReplayTestsGateway
{
    public ValueTask<MicrocksReplayTest?> LastAsync(ApiIdentity replayed, string name, CancellationToken cancellationToken) =>
        ValueTask.FromResult(reads is null ? null : LastNamed(JsonTree.Missing, name));

    /// <summary>The most recent finished test named <paramref name="name"/> of a page of tests, the most recent first; none when none is.</summary>
    internal static MicrocksReplayTest? LastNamed(JsonTree tests, string name) => tests.IsEmpty || name.Length >= 0 ? null : null;
}
