using System.Text.RegularExpressions;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Addresses;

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

    /// <summary>What the reference of a tag begins with.</summary>
    internal const string Tags = "refs/tags/";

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

    /// <summary>
    /// The file this importer URL reads in this repository of Azure DevOps (EP-007), its <c>path</c>, and the revision it names: a branch by its
    /// name, a tag as <c>refs/tags/…</c>, a commit by its identifier; no revision for the default branch. The REST API names it by
    /// <c>versionDescriptor.version</c> and its kind apart, a page by one text, <c>GBmain</c>, <c>GTv2</c> or <c>GC3f9c…</c>. None for a URL whose
    /// path is no path of a file.
    /// </summary>
    public static PublishedContractFile? FileOf(ImporterUrl url, RepositoryName repository) =>
        url.Parameter("path")?.TrimStart('/') is { } path && path.Split('/').All(IsName) ? new PublishedContractFile(repository, path, RevisionOf(url)) : null;

    /// <summary>Whether this segment of a path names a folder or a file, and no step out of its place.</summary>
    private static bool IsName(string segment) => segment.Length > 0 && segment is not ("." or "..") && !segment.Contains('\\', StringComparison.Ordinal);

    private static string? RevisionOf(ImporterUrl url)
    {
        if (Descriptor(url, "version") is { } version)
        {
            return Descriptor(url, "versionType")?.ToUpperInvariant() switch
            {
                "TAG" => Tags + version,
                "COMMIT" => Commit(version),
                _ => version,
            };
        }

        return url.Parameter("version") switch
        {
            { Length: > 2 } page when page.StartsWith("GT", StringComparison.Ordinal) => Tags + page[2..],
            { Length: > 2 } page when page.StartsWith("GB", StringComparison.Ordinal) => page[2..],
            { Length: > 2 } page when page.StartsWith("GC", StringComparison.Ordinal) => Commit(page[2..]),
            var name => name,
        };
    }

    /// <summary>The identifier of a commit as git writes it, whatever the case of the URL: it is what tells it from a branch.</summary>
    private static string Commit(string identifier) => identifier.ToLowerInvariant();

    /// <summary>This field of the version the REST API is asked for, in one of the ways a URL writes it.</summary>
    private static string? Descriptor(ImporterUrl url, string field) =>
        url.Parameter("versionDescriptor." + field) ?? url.Parameter("versionDescriptor%5B" + field + "%5D") ?? url.Parameter("versionDescriptor[" + field + "]");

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
