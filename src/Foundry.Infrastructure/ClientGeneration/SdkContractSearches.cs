using System.Collections.Concurrent;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the passes remember of the commits they looked for (EP-007), in memory, one version per API: the commit found, or none.
/// A search reads the list of the last commits, then the file at each: its result stands for <see cref="Rest"/>, so that a version whose commit
/// is not found is neither looked for at each pass nor told more than once. A restart of Foundry forgets it.
/// </summary>
internal sealed class SdkContractSearches(TimeProvider clock, Action<string>? told = null)
{
    internal static readonly TimeSpan Rest = TimeSpan.FromHours(6);

    private readonly ConcurrentDictionary<ApiName, Search> last = new();
    private readonly Action<string> told = told ?? StoreFiles.Warn;

    /// <summary>The result of the last search of this version, while it stands; none when it is to look for.</summary>
    public Search? Of(ApiIdentity api) =>
        last.GetValueOrDefault(api.Name) is { } search && search.Version == api.Version && clock.GetUtcNow() < search.Until ? search : null;

    public void Keep(ApiIdentity api, ContractOrigin? origin)
    {
        var alreadyTold = last.GetValueOrDefault(api.Name) is { Origin: null } former && former.Version == api.Version;
        last[api.Name] = new Search(api.Version, origin, clock.GetUtcNow() + Rest);
        if (origin is null && !alreadyTold)
        {
            told(Escaped.Line($"SDK of {api.Name.Value}: version {api.Version.Value} is in force but its contract was not found in git, so that its SDK repository does not follow it. "
                + "Microcks must import it from a file of a repository of GitHub or Azure DevOps bound to a team, and one of the last ten commits of that file declare this title and this version. "
                + $"Looked for again in {Rest.TotalHours} hours, or when Foundry starts."));
        }
    }

    /// <summary>One search: the version, the commit found or none, and until when it stands.</summary>
    internal sealed record Search(ApiVersion Version, ContractOrigin? Origin, DateTimeOffset Until);
}
