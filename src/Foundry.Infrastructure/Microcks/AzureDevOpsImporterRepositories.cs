using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The Azure DevOps repository a Microcks importer reads its artifact from, told from the importer's repository URL (API
/// ownership rule): a file of <c>dev.azure.com</c>
/// (<c>/organization/project/_apis/git/repositories/name/items?path=...</c>, <c>/organization/project/_git/name?path=...</c>),
/// of the legacy <c>organization.visualstudio.com</c> (<c>/project/_git/name</c>, <c>/DefaultCollection/project/_git/name</c>,
/// and its <c>_apis</c> form), or of the Azure DevOps Server Foundry is set to (<c>foundry.azure-devops.url</c>,
/// <c>https://server/tfs</c>: <c>/tfs/collection/project/_git/name</c>, the collection read as the organization). Names
/// are percent-decoded; a name that is not a git name (a project with a space) names no repository. A repository given by
/// its id (a UUID, which says nothing of the organization or project holding it), or by the short form
/// <c>/organization/_git/name</c>, names no repository either: the API has no owner. The path is normalized and checked as
/// <see cref="ImporterRepositories"/> says.
/// </summary>
internal sealed partial class AzureDevOpsImporterRepositories(ImporterUrl server)
{
    private const string DevAzure = "dev.azure.com";
    private const string VisualStudio = ".visualstudio.com";
    private const string DefaultCollection = "DefaultCollection";
    private const string Git = "_git";

    private static readonly string[] Api = ["_apis", "git", "repositories"];

    /// <summary>The repository of this importer URL; none for any other URL.</summary>
    public RepositoryName? Of(ImporterUrl url)
    {
        var host = url.HostName();
        var segments = url.Segments();
        if (host == DevAzure)
        {
            return Repository(segments);
        }
        if (host.EndsWith(VisualStudio, StringComparison.Ordinal))
        {
            return Repository([host[..^VisualStudio.Length], .. segments.SkipWhile(segment => string.Equals(segment, DefaultCollection, StringComparison.OrdinalIgnoreCase))]);
        }
        return OnServer(url) && ImporterUrl.Under(segments, server.Segments()) is { } under ? Repository(under) : null;
    }

    /// <summary>Whether this URL is on a host of Azure DevOps Foundry reads.</summary>
    public bool Hosts(ImporterUrl url)
    {
        var host = url.HostName();
        return host == DevAzure || host.EndsWith(VisualStudio, StringComparison.Ordinal) || OnServer(url);
    }

    private bool OnServer(ImporterUrl url) => url.HostName() == server.HostName() && url.EffectivePort() == server.EffectivePort();

    /// <summary><c>organization/project/_git/name...</c> or <c>organization/project/_apis/git/repositories/name...</c>.</summary>
    private static RepositoryName? Repository(IReadOnlyList<string> segments)
    {
        if (segments.Count >= 4 && string.Equals(segments[2], Git, StringComparison.OrdinalIgnoreCase))
        {
            return Named(segments, 3);
        }
        return segments.Count >= 6 && Marked(segments) ? Named(segments, 5) : null;
    }

    private static bool Marked(IReadOnlyList<string> segments) =>
        Enumerable.Range(0, Api.Length).All(index => string.Equals(segments[2 + index], Api[index], StringComparison.OrdinalIgnoreCase));

    /// <summary>The repository by its name; none when it is given by its id.</summary>
    private static RepositoryName? Named(IReadOnlyList<string> segments, int name) =>
        Identifier().IsMatch(segments[name]) ? null : new RepositoryName(Forge.AzureDevOps, segments[0] + "/" + segments[1] + "/" + segments[name]);

    [GeneratedRegex(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z")]
    private static partial Regex Identifier();
}
