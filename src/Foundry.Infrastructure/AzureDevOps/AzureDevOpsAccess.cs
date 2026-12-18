using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// Foundry's access to Azure DevOps, built once when it starts: with one token at an explicit URL, or none. It hands out
/// the gateways that read contracts and the pull requests of a bound repository (Test design) and the one that opens pull
/// requests (Proposal and decision). A bad configuration (a URL that is not HTTPS, a token file without a token, an unknown
/// token kind) is refused here, so Foundry does not start with it.
/// </summary>
internal sealed class AzureDevOpsAccess
{
    private readonly AzureDevOpsReads reads;

    private AzureDevOpsAccess(AzureDevOpsReads reads, IForgePullRequests pullRequests, IPullRequestMergesGateway merges, IRepositoryPullRequestsGateway pullRequestReads)
    {
        this.reads = reads;
        PullRequests = pullRequests;
        Updates = pullRequests;
        Merges = merges;
        PullRequestReads = pullRequestReads;
    }

    public IRepositoryContractsGateway Contracts => reads.Contracts;

    /// <summary>The gateway that lists the files of a branch (E5.6).</summary>
    public IRepositoryContractFilesGateway Files => reads.Files;

    public IPullRequestForgeGateway PullRequests { get; }

    /// <summary>The gateway that rewrites a pull request active from a branch (FR-302, Q2).</summary>
    public IForgePullRequestUpdates Updates { get; }

    /// <summary>The gateway that reads and completes a pull request Foundry opened (E4.3).</summary>
    public IPullRequestMergesGateway Merges { get; }

    /// <summary>The gateway that reads the pull requests of a bound repository and their contract files (FR-301).</summary>
    public IRepositoryPullRequestsGateway PullRequestReads { get; }

    /// <summary>No Azure DevOps token: every read and every pull request is unavailable.</summary>
    public static AzureDevOpsAccess None()
    {
        var none = new NoAzureDevOps();
        return new AzureDevOpsAccess(new AzureDevOpsReads(none, none), none, none, none);
    }

    /// <summary>Azure DevOps at this URL (<c>https://dev.azure.com</c>), with this token, every exchange bounded by the timeout.</summary>
    public static AzureDevOpsAccess Of(Uri url, TimeSpan timeout, AzureDevOpsToken token) => Of(url, timeout, token, new ConsoleForgeLog());

    /// <summary>The same, telling the branches it leaves behind to this log.</summary>
    public static AzureDevOpsAccess Of(Uri url, TimeSpan timeout, AzureDevOpsToken token, IForgeLog log)
    {
        var api = new AzureDevOpsApi(url, timeout, token);
        var contracts = new AzureDevOpsContracts(api);
        return new AzureDevOpsAccess(new AzureDevOpsReads(contracts, contracts), new AzureDevOpsPullRequests(api, log), new AzureDevOpsPullRequestMerges(api), new AzureDevOpsOpenPullRequests(api));
    }
}
