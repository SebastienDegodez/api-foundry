using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The gateways to git repositories, one per forge, behind the forge-neutral ports (E1.1, E1.5): a contract is read, and a
/// pull request opened or the pull requests open on it read (FR-301), by the gateway of its repository's forge
/// (<c>github</c>, <c>azure-devops</c>). A forge without a
/// gateway is unavailable, the others stay usable.
/// </summary>
public sealed class ForgeRoutes : IRepositoryContractsGateway, IRepositoryContractFilesGateway, IPullRequestForgeGateway, IRepositoryPullRequestsGateway
{
    private readonly Dictionary<Forge, IRepositoryContractsGateway> contracts;
    private readonly Dictionary<Forge, IPullRequestForgeGateway> pullRequests;
    private readonly Dictionary<Forge, IRepositoryContractFilesGateway> files;
    private readonly Dictionary<Forge, IRepositoryPullRequestsGateway> pullRequestReads = [];

    public ForgeRoutes(IReadOnlyDictionary<Forge, IRepositoryContractsGateway> contracts, IReadOnlyDictionary<Forge, IPullRequestForgeGateway> pullRequests)
        : this(contracts, pullRequests, new Dictionary<Forge, IRepositoryContractFilesGateway>())
    {
    }

    /// <summary>With the gateways that list a branch's files, by forge (E5.6).</summary>
    public ForgeRoutes(
        IReadOnlyDictionary<Forge, IRepositoryContractsGateway> contracts,
        IReadOnlyDictionary<Forge, IPullRequestForgeGateway> pullRequests,
        IReadOnlyDictionary<Forge, IRepositoryContractFilesGateway> files)
    {
        this.contracts = new Dictionary<Forge, IRepositoryContractsGateway>(contracts);
        this.pullRequests = new Dictionary<Forge, IPullRequestForgeGateway>(pullRequests);
        this.files = new Dictionary<Forge, IRepositoryContractFilesGateway>(files);
    }

    /// <summary>With the gateways that read the pull requests open on a bound repository, by forge (FR-301).</summary>
    public ForgeRoutes(
        IReadOnlyDictionary<Forge, IRepositoryContractsGateway> contracts,
        IReadOnlyDictionary<Forge, IPullRequestForgeGateway> pullRequests,
        IReadOnlyDictionary<Forge, IRepositoryContractFilesGateway> files,
        IReadOnlyDictionary<Forge, IRepositoryPullRequestsGateway> pullRequestReads)
        : this(contracts, pullRequests, files)
    {
        this.pullRequestReads = new Dictionary<Forge, IRepositoryPullRequestsGateway>(pullRequestReads);
    }

    public RepositoryFiles? FilesOn(RepositoryBranch branch)
    {
        var forge = branch.Repository.Forge;
        return (files.GetValueOrDefault(forge) ?? throw new RepositoryUnavailableException(forge)).FilesOn(branch);
    }

    public ContractDocument? ContractAt(ContractLocation location)
    {
        var forge = location.Branch.Repository.Forge;
        return (contracts.GetValueOrDefault(forge) ?? throw new RepositoryUnavailableException(forge)).ContractAt(location);
    }

    public OpenedPullRequest Open(PullRequestDelivery delivery)
    {
        var forge = delivery.Base().Repository.Forge;
        return (pullRequests.GetValueOrDefault(forge) ?? throw new ForgeUnavailableException(forge)).Open(delivery);
    }

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => PullRequestsOn(repository).OpenOn(repository);

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
        PullRequestsOn(repository).ContractsOf(repository, pullRequest);

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => PullRequestsOn(repository).OutcomeOf(repository, number);

    private IRepositoryPullRequestsGateway PullRequestsOn(RepositoryName repository) =>
        pullRequestReads.GetValueOrDefault(repository.Forge) ?? throw new RepositoryUnavailableException(repository.Forge);
}
