using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.GitHub;

/// <summary>
/// Foundry's access to GitHub, built once when it starts: as one GitHub App at an explicit API URL, or none. It hands out
/// the gateway that reads contracts (Test design) and the one that opens pull requests (Proposal and decision). A bad
/// configuration (an API URL that is not HTTPS, a key file without an RSA key) is refused here, so Foundry does not start
/// with it.
/// </summary>
internal sealed class GitHubAccess
{
    private GitHubAccess(IRepositoryContractsGateway contracts, IRepositoryContractFilesGateway files, IForgePullRequests pullRequests, IPullRequestMergesGateway merges, IRepositoryPullRequestsGateway pullRequestReads, (ISdkRepositoryForgesGateway Reader, ISdkRepositoryForge Initialisations, ISdkContractForge Contracts)? sdk)
    {
        SdkRepositories = sdk?.Reader;
        SdkInitialisations = sdk?.Initialisations;
        SdkContracts = sdk?.Contracts;
        Contracts = contracts;
        Files = files;
        PullRequests = pullRequests;
        Updates = pullRequests;
        Merges = merges;
        PullRequestReads = pullRequestReads;
    }

    public IRepositoryContractsGateway Contracts { get; }

    /// <summary>The gateway that lists the files of a branch (E5.6).</summary>
    public IRepositoryContractFilesGateway Files { get; }

    public IPullRequestForgeGateway PullRequests { get; }

    /// <summary>The gateway that rewrites a pull request open from a branch (FR-302, Q2).</summary>
    public IForgePullRequestUpdates Updates { get; }

    /// <summary>The gateway that reads and merges a pull request Foundry opened (E4.3).</summary>
    public IPullRequestMergesGateway Merges { get; }

    /// <summary>The gateway that reads the pull requests open on a bound repository and their contract files (FR-301).</summary>
    public IRepositoryPullRequestsGateway PullRequestReads { get; }

    /// <summary>The reader of SDK repositories, as the App (EP-007); none without a GitHub App.</summary>
    public ISdkRepositoryForgesGateway? SdkRepositories { get; }

    /// <summary>The initialisation of SDK repositories, as the App (EP-007); none without a GitHub App.</summary>
    public ISdkRepositoryForge? SdkInitialisations { get; }

    /// <summary>The contracts SDK repositories are generated from, and what the CI of these is told and known by, as the App (EP-007); none without a GitHub App.</summary>
    public ISdkContractForge? SdkContracts { get; }

    /// <summary>The repositories whose pipeline reads a contract, as the App (EP-007); none without a GitHub App.</summary>
    public IPipelineRepositories? Pipelines { get; private init; }

    /// <summary>What the teams write beside their contracts, as the App; none without a GitHub App.</summary>
    public IRepositoryFilesForge? BesideContracts { get; private init; }

    /// <summary>The sandbox repository of the mocks of the partners, as the App (FR-604); none without a GitHub App.</summary>
    public ISandboxRepositoryForgeGateway? Sandbox { get; private init; }

    /// <summary>
    /// The web address of the GitHub of its API, where a person reads a repository: <c>https://github.com/</c>, or the host of a
    /// GitHub Enterprise Server whose API is <c>https://host/api/v3</c>.
    /// </summary>
    public Uri Web { get; private init; } = PublicGitHub;

    private static readonly Uri PublicGitHub = new("https://github.com/");

    /// <summary>No GitHub App: every read and every pull request is unavailable.</summary>
    public static GitHubAccess None()
    {
        var none = new NoGitHub();
        return new GitHubAccess(none, none, none, none, none, null);
    }

    /// <summary>The GitHub App of this key, at this API URL (<c>https://api.github.com</c>), every exchange bounded by the timeout.</summary>
    public static GitHubAccess Of(Uri api, TimeSpan timeout, GitHubAppKey key) => Of(api, timeout, key, new ConsoleForgeLog());

    /// <summary>The same, telling what it leaves behind to this log.</summary>
    public static GitHubAccess Of(Uri api, TimeSpan timeout, GitHubAppKey key, IForgeLog log)
    {
        var app = new GitHubApp(new GitHubApi(api, timeout), key, TimeProvider.System);
        var contracts = new GitHubContracts(app);
        return new GitHubAccess(contracts, contracts, new GitHubPullRequests(app), new GitHubPullRequestMerges(app, log), new GitHubOpenPullRequests(app), (new GitHubSdkRepositories(app), new GitHubSdkInitialisations(app), new GitHubSdkContracts(app)))
        {
            BesideContracts = new GitHubRepositoryFiles(app),
            Web = WebOf(api),
            Sandbox = new GitHubSandboxRepositories(app, log),
            Pipelines = new GitHubPipelineRepositories(app),
        };
    }

    /// <summary>The web address of the GitHub of this API: the host of a GitHub Enterprise Server (<c>…/api/v3</c>), else public GitHub.</summary>
    internal static Uri WebOf(Uri api) =>
        api.AbsolutePath.TrimEnd('/').EndsWith("/api/v3", StringComparison.OrdinalIgnoreCase) ? new Uri(api, "/") : PublicGitHub;
}
