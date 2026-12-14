using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// The asynchronous twins of the forge-neutral reads are routed like the synchronous ones: each goes to the gateway of its
/// repository's forge (E1.1, E1.5), and a forge without one is unavailable, naming it.
/// </summary>
public sealed class ForgeRoutesAsyncTests
{
    private static readonly ContractLocation OnGitHub = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");
    private static readonly RepositoryName Repository = new(Forge.GitHub, "payments/order-api");
    private static readonly RepositoryBranch Branch = RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main");
    private static readonly OpenPullRequest Open = new(7, new Uri("https://github.example.com/payments/order-api/pull/7"), "feature");

    [Fact]
    public async Task Each_read_goes_to_the_gateway_of_its_repositorys_forge()
    {
        var token = TestContext.Current.CancellationToken;
        var answering = new Answering();
        var routes = new ForgeRoutes(
            new Dictionary<Forge, IRepositoryContractsGateway> { [Forge.GitHub] = answering },
            new Dictionary<Forge, IPullRequestForgeGateway>(),
            new Dictionary<Forge, IRepositoryContractFilesGateway> { [Forge.GitHub] = answering },
            new Dictionary<Forge, IRepositoryPullRequestsGateway> { [Forge.GitHub] = answering });

        Assert.Equal(new ContractDocument("openapi.yaml", "answered"), await routes.ContractAtAsync(OnGitHub, token));
        var files = await routes.FilesOnAsync(Branch, token);
        Assert.Equal(["openapi.yaml"], files!.Paths);
        Assert.False(files.Truncated);
        Assert.Equal(new[] { Open }, await routes.OpenOnAsync(Repository, token));
        Assert.Equal(new[] { new PullRequestContract("openapi.yaml", "answered") }, await routes.ContractsOfAsync(Repository, Open, token));
        Assert.Equal(new PullRequestOutcome(PullRequestState.Open, null), await routes.OutcomeOfAsync(Repository, 7, token));
    }

    [Fact]
    public async Task A_forge_without_a_gateway_is_unavailable_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var routes = new ForgeRoutes(new Dictionary<Forge, IRepositoryContractsGateway>(), new Dictionary<Forge, IPullRequestForgeGateway>());

        var failure = await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await routes.ContractAtAsync(OnGitHub, token));

        Assert.Equal(Forge.GitHub, failure.Forge);
    }

    /// <summary>A gateway of the three reads that answers each one from its own name.</summary>
    private sealed class Answering : IRepositoryContractsGateway, IRepositoryContractFilesGateway, IRepositoryPullRequestsGateway
    {
        public ContractDocument? ContractAt(ContractLocation location) => new(location.Path.Value, "answered");

        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ContractAt(location));

        public RepositoryFiles? FilesOn(RepositoryBranch branch) => new(["openapi.yaml"], false);

        public ValueTask<RepositoryFiles?> FilesOnAsync(RepositoryBranch branch, CancellationToken cancellationToken) =>
            ValueTask.FromResult(FilesOn(branch));

        public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository) => [Open];

        public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            ValueTask.FromResult(OpenOn(repository));

        public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest) =>
            [new PullRequestContract("openapi.yaml", "answered")];

        public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
            ValueTask.FromResult(ContractsOf(repository, pullRequest));

        public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number) => new(PullRequestState.Open, null);

        public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
            ValueTask.FromResult(OutcomeOf(repository, number));
    }
}
