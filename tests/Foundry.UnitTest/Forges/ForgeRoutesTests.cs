using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.UnitTest.Forges;

/// <summary>
/// A repository is reached by the gateway of its forge (E1.1, E1.5); a forge without one is unavailable, naming it.
/// </summary>
public sealed class ForgeRoutesTests
{
    private static readonly ContractLocation OnGitHub = ContractLocation.Of(Forge.GitHub, "payments/order-api", "main", "openapi.yaml");
    private static readonly ContractLocation OnAzureDevOps = ContractLocation.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main", "openapi.yaml");

    [Fact]
    public async Task Reads_a_contract_with_the_gateway_of_its_repositorys_forge()
    {
        var routes = new ForgeRoutes(
            new Dictionary<Forge, IRepositoryContractsGateway> { [Forge.GitHub] = new Named("github"), [Forge.AzureDevOps] = new Named("azure-devops") },
            new Dictionary<Forge, IPullRequestForgeGateway>());

        Assert.Equal("github", (await routes.ContractAtAsync(OnGitHub, TestContext.Current.CancellationToken))!.Content);
        Assert.Equal("azure-devops", (await routes.ContractAtAsync(OnAzureDevOps, TestContext.Current.CancellationToken))!.Content);
    }

    [Fact]
    public async Task Opens_a_pull_request_with_the_gateway_of_its_base_repositorys_forge()
    {
        var routes = new ForgeRoutes(
            new Dictionary<Forge, IRepositoryContractsGateway>(),
            new Dictionary<Forge, IPullRequestForgeGateway>
            {
                [Forge.GitHub] = new Opening("https://github.example/1"),
                [Forge.AzureDevOps] = new Opening("https://dev.azure.example/1"),
            });

        Assert.Equal(new Uri("https://github.example/1"), (await routes.OpenAsync(Delivery(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main")), TestContext.Current.CancellationToken)).Address);
        Assert.Equal(new Uri("https://dev.azure.example/1"), (await routes.OpenAsync(Delivery(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main")), TestContext.Current.CancellationToken)).Address);
    }

    [Fact]
    public async Task Opens_a_pull_request_asynchronously_with_the_gateway_of_its_base_repositorys_forge()
    {
        var token = TestContext.Current.CancellationToken;
        var routes = new ForgeRoutes(
            new Dictionary<Forge, IRepositoryContractsGateway>(),
            new Dictionary<Forge, IPullRequestForgeGateway>
            {
                [Forge.GitHub] = new Opening("https://github.example/1"),
                [Forge.AzureDevOps] = new Opening("https://dev.azure.example/1"),
            });

        Assert.Equal(new Uri("https://github.example/1"), (await routes.OpenAsync(Delivery(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main")), token)).Address);
        Assert.Equal(new Uri("https://dev.azure.example/1"), (await routes.OpenAsync(Delivery(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main")), token)).Address);
    }

    [Fact]
    public async Task A_forge_without_gateway_cannot_open_a_pull_request_asynchronously()
    {
        var routes = new ForgeRoutes(new Dictionary<Forge, IRepositoryContractsGateway>(), new Dictionary<Forge, IPullRequestForgeGateway>());

        var failure = await Assert.ThrowsAsync<ForgeUnavailableException>(async () =>
            await routes.OpenAsync(Delivery(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main")), TestContext.Current.CancellationToken));

        Assert.Equal(Forge.AzureDevOps, failure.Forge);
    }

    [Fact]
    public async Task A_forge_without_gateway_is_unavailable()
    {
        var routes = new ForgeRoutes(
            new Dictionary<Forge, IRepositoryContractsGateway> { [Forge.GitHub] = new Named("github") },
            new Dictionary<Forge, IPullRequestForgeGateway> { [Forge.GitHub] = new Opening("https://github.example/1") });

        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(() => routes.ContractAtAsync(OnAzureDevOps, TestContext.Current.CancellationToken).AsTask())).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<ForgeUnavailableException>(
            async () => await routes.OpenAsync(Delivery(RepositoryBranch.Of(Forge.AzureDevOps, "contoso/Payments/order-api", "main")), TestContext.Current.CancellationToken))).Forge);
    }

    private static global::Foundry.Domain.Proposal.PullRequestDelivery Delivery(RepositoryBranch @base)
    {
        var content = new ProposedContent(
            new ProposalSubject(ApiIdentity.Of("Order API", "1.3"), new FileStem("order-api-1.3")),
            new ProposedFiles([]), new CoverageReport([]));
        return global::Foundry.Domain.Proposal.PullRequestDelivery.Of(@base, new ProposalId("7f3a9c2e"),
            new ApprovedSnapshot(new DeliveryContent(content, new PullRequestText("foundry: examples for Order API 1.3", ""))));
    }

    private sealed class Named(string content) : IRepositoryContractsGateway
    {
        public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(new ContractDocument(location.Path.Value, content));
    }

    private sealed class Opening(string address) : IPullRequestForgeGateway
    {
        public ValueTask<Uri?> AddressOfAsync(Foundry.Domain.SharedKernel.RepositoryName repository, Foundry.Domain.SharedKernel.BranchName head, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Uri?>(null);

        public ValueTask<OpenedPullRequest> OpenAsync(global::Foundry.Domain.Proposal.PullRequestDelivery delivery, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Open(delivery));

        public OpenedPullRequest Open(global::Foundry.Domain.Proposal.PullRequestDelivery delivery) => new(new Uri(address), delivery.Branch());
    }
}
