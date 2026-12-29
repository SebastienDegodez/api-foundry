using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.Addresses;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The GitHub repository a Microcks importer reads its artifact from, told from the importer's repository URL (API
/// ownership rule): a file of <c>github.com</c> (<c>/owner/name/raw/main/openapi.yaml</c>, <c>/owner/name/blob/...</c>),
/// of <c>raw.githubusercontent.com</c> (<c>/owner/name/main/openapi.yaml</c>), of the GitHub REST API Foundry is set to
/// (<c>foundry.github.url</c>: <c>/repos/owner/name/contents/...</c>), or, for a GitHub Enterprise Server
/// (<c>https://github.example/api/v3</c>), of its web host (<c>/owner/name/...</c>, <c>/raw/owner/name/...</c>); the Azure
/// DevOps repository of an Azure DevOps file (<see cref="AzureDevOpsImporterRepositories"/>). Hosts are read in lower
/// case, <c>www.</c> dropped, the scheme's default port written or not. The path is normalized first, as the forge
/// resolves it when Microcks fetches the file: a <c>.</c> or <c>..</c> segment left over, written or percent-encoded, names
/// no repository; each segment is percent-decoded apart, so an encoded <c>/</c> stays inside its segment (and is no git
/// name). Each URL names a repository of its own forge only, and of the GitHub Foundry reads: while Foundry reads a GitHub
/// Enterprise Server, a github.com file names no repository, since the same owner and name there is another repository
/// than the one an administrator bound. Any other URL (GitLab, a plain HTTP server) names no repository Foundry knows: the
/// API has no owner.
/// </summary>
internal sealed class ImporterRepositories
{
    private const string GitHubCom = "github.com";
    private const string RawGitHub = "raw.githubusercontent.com";
    private const string EnterpriseApi = "/api/v3";
    private const string Repos = "repos";
    private const string Raw = "raw";
    private const string Blob = "blob";
    private const string Contents = "contents";
    private const string Git = ".git";

    private readonly ImporterUrl api;
    private readonly AzureDevOpsImporterRepositories azureDevOps;

    /// <summary>
    /// Reads the files of GitHub at <paramref name="gitHubApi"/> (<c>foundry.github.url</c>) and of Azure DevOps at
    /// <paramref name="azureDevOps"/> (<c>foundry.azure-devops.url</c>).
    /// </summary>
    public ImporterRepositories(Uri gitHubApi, Uri azureDevOps)
    {
        api = ImporterUrl.Parse(gitHubApi.OriginalString);
        this.azureDevOps = new AzureDevOpsImporterRepositories(ImporterUrl.Parse(azureDevOps.OriginalString));
    }

    /// <summary>The repository of this importer URL; none for any other URL.</summary>
    public RepositoryName? Of(string repositoryUrl)
    {
        try
        {
            return Named(ImporterUrl.Parse(repositoryUrl.Trim()));
        }
        catch (Exception unreadable) when (unreadable is ArgumentException or RepositoryLocationInvalidException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// The file this importer URL reads in its repository, and the branch, the tag or the commit it names (EP-007); none for a URL that names no
    /// file. For Azure DevOps, see <see cref="AzureDevOpsImporterRepositories.FileOf"/>. On GitHub, a name of branch holding a <c>/</c> cannot be told from the path that
    /// follows it: its first segment is read as the branch, unless the URL is one of the REST API, which names it apart.
    /// </summary>
    public PublishedContractFile? FileOf(string repositoryUrl)
    {
        if (Of(repositoryUrl) is not { } repository)
        {
            return null;
        }

        var url = ImporterUrl.Parse(repositoryUrl.Trim());
        if (repository.Forge == Forge.AzureDevOps)
        {
            return AzureDevOpsImporterRepositories.FileOf(url, repository);
        }

        var segments = url.Segments();
        if (SameHost(url) && ImporterUrl.Under(segments, api.Segments())?.ToList() is [Repos, _, _, Contents, _, ..] underApi)
        {
            return File(repository, underApi[4..], url.Parameter("ref"));
        }

        var afterName = url.HostName() == RawGitHub || (OnEnterprise() && segments[0] == Raw)
            ? segments.Skip(segments[0] == Raw && url.HostName() != RawGitHub ? 3 : 2)
            : segments.Count > 2 && segments[2] is Raw or Blob ? segments.Skip(3) : [];
        List<string> named = [.. afterName];
        return named switch
        {
            ["refs", "heads" or "tags", var revision, _, ..] => File(repository, named[3..], revision),
            [var revision, _, ..] => File(repository, named[1..], revision),
            _ => null,
        };
    }

    private static PublishedContractFile File(RepositoryName repository, List<string> path, string? revision) =>
        new(repository, string.Join('/', path), revision);

    /// <summary>Why this importer URL names no repository, for a person: never the URL itself, which may carry a token, only its host.</summary>
    public string UnnamedReason(string repositoryUrl)
    {
        try
        {
            var url = ImporterUrl.Parse(repositoryUrl.Trim());
            var host = url.HostName();
            var gitHubCom = host is GitHubCom or RawGitHub;
            if (gitHubCom && OnEnterprise())
            {
                return "its host " + host + " is github.com, while Foundry reads the repositories of a GitHub Enterprise Server, where the same owner and name is another repository";
            }
            return gitHubCom || SameHost(url) || azureDevOps.Hosts(url)
                ? "its path on " + host + " names no repository Foundry can bind (a . or .. segment, an encoded /, a repository id, a name with a space or another character git refuses)"
                : "its host " + host + " is neither GitHub nor Azure DevOps";
        }
        catch (ArgumentException)
        {
            return "its URL is not readable";
        }
    }

    private RepositoryName? Named(ImporterUrl url)
    {
        var host = url.HostName();
        var segments = url.Segments();
        if (host is GitHubCom or RawGitHub)
        {
            return OnEnterprise() ? null : Repository(segments, 0);
        }
        if (azureDevOps.Of(url) is { } onAzureDevOps)
        {
            return onAzureDevOps;
        }
        if (SameHost(url) && ImporterUrl.Under(segments, api.Segments()) is { } underApi)
        {
            return ApiRepository(underApi);
        }
        return SameHost(url) && OnEnterprise() ? Repository(segments, segments[0] == Raw ? 1 : 0) : null;
    }

    /// <summary>Whether Foundry reads a GitHub Enterprise Server rather than github.com.</summary>
    private bool OnEnterprise() => api.DecodedPath() == EnterpriseApi;

    private bool SameHost(ImporterUrl url) => url.HostName() == api.HostName() && url.EffectivePort() == api.EffectivePort();

    private static RepositoryName? ApiRepository(IReadOnlyList<string> segments) =>
        segments.Count < 3 || segments[0] != Repos ? null : Repository(segments, 1);

    private static RepositoryName? Repository(IReadOnlyList<string> segments, int first)
    {
        if (segments.Count < first + 2)
        {
            return null;
        }
        var name = segments[first + 1];
        return new RepositoryName(Forge.GitHub, segments[first] + "/" + (name.EndsWith(Git, StringComparison.Ordinal) ? name[..^Git.Length] : name));
    }
}
