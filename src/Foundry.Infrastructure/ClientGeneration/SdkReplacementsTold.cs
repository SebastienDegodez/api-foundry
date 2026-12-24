using System.Collections.Concurrent;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The repositories found in the place of an SDK repository and already told (EP-007), in memory: only an operator changes that, so
/// that it is told once for each repository that takes the name, not at every pass. A restart of Foundry forgets it.
/// </summary>
internal sealed class SdkReplacementsTold
{
    private readonly ConcurrentDictionary<(RepositoryName Name, string Id), bool> told = new();

    /// <summary>The failures of a pass without the replacements told before; those of this pass are now told.</summary>
    public IReadOnlyList<Exception> StillToTell(AggregateException failed) =>
        [.. failed.InnerExceptions.Where(failure => failure is not SdkRepositoryReplacedException replaced || told.TryAdd((replaced.Repository, replaced.Now.Id), true))];
}
