using Foundry.Application.Design.Published;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Forges;
using Foundry.IntegrationTest.Containers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// The pull requests of a repository bound to a team space, read on Azure DevOps as on GitHub (FR-301), against Azure
/// DevOps simulated by a real Microcks in a container (<see cref="AzureDevOpsSimulation"/>, PRD §11 Tests): those
/// active, the contract files one of them changes read at its head commit, and what became of one (active, completed on
/// its <c>closedDate</c>, abandoned; none for another status, or completed without a date), with a token that may only
/// read code.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class AzureDevOpsPullRequestReadsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Head = "a1b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0";
    private const string PullRequests = "https://dev.azure.com/contoso/Payments/_git/payments-contracts/pullrequest/";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly RepositoryName PaymentsContracts = new(Forge.AzureDevOps, "contoso/Payments/payments-contracts");
    private static readonly OpenPullRequest Proposal = new(42, new Uri(PullRequests + "42"), Head, "main");

    private static ForgeSimulation Simulation => AzureDevOpsSimulation.Simulation;

    [Fact]
    public async Task Lists_the_active_pull_requests_of_an_Azure_DevOps_repository_asynchronously()
    {
        var open = await Composed().OpenOnAsync(PaymentsContracts, TestContext.Current.CancellationToken);

        Assert.Equal([Proposal, new OpenPullRequest(43, new Uri(PullRequests + "43"), "b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1", "release/3.x")], open);
    }

    [Fact]
    public async Task Lists_the_active_pull_requests_of_an_Azure_DevOps_repository_through_the_forge_routes()
    {
        var open = await Composed().OpenOnAsync(PaymentsContracts, TestContext.Current.CancellationToken);

        Assert.Equal([Proposal, new OpenPullRequest(43, new Uri(PullRequests + "43"), "b2c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1", "release/3.x")], open);
    }

    [Fact]
    public async Task Reads_the_contract_files_a_pull_request_changes_at_its_head_commit()
    {
        var contracts = await Reads().ContractsOfAsync(PaymentsContracts, Proposal, TestContext.Current.CancellationToken);

        Assert.Equal([new PullRequestContract("acme-payments.yaml",
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/api-changes/acme-payments-3.0.0.yaml"), TestContext.Current.CancellationToken))],
            contracts);
    }

    [Theory]
    [InlineData(42, PullRequestState.Open, null)]
    [InlineData(40, PullRequestState.Merged, "2026-12-10T14:05:00Z")]
    [InlineData(41, PullRequestState.Closed, null)]
    public async Task Tells_what_became_of_a_pull_request(int number, PullRequestState state, string? mergedAt) =>
        Assert.Equal(new PullRequestOutcome(state, mergedAt is null ? null : DateTimeOffset.Parse(mergedAt, System.Globalization.CultureInfo.InvariantCulture)),
            await Reads().OutcomeOfAsync(PaymentsContracts, number, TestContext.Current.CancellationToken));

    [Theory]
    [InlineData(44)]
    [InlineData(45)]
    public async Task A_status_not_foreseen_or_a_merge_without_its_date_gives_no_outcome(int number) =>
        Assert.Null(await Reads().OutcomeOfAsync(PaymentsContracts, number, TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_pull_request_Azure_DevOps_does_not_know_has_no_outcome() =>
        Assert.Null(await Reads().OutcomeOfAsync(PaymentsContracts, 99, TestContext.Current.CancellationToken));

    [Fact]
    public async Task Reads_no_repository_of_another_forge()
    {
        var onGitHub = new RepositoryName(Forge.GitHub, "acme/payments-contracts");
        var before = await Simulation.SettledCallsAsync(infrastructure);

        Assert.Empty(await Reads().OpenOnAsync(onGitHub, TestContext.Current.CancellationToken));
        Assert.Empty(await Reads().ContractsOfAsync(onGitHub, Proposal, TestContext.Current.CancellationToken));
        Assert.Null(await Reads().OutcomeOfAsync(onGitHub, 42, TestContext.Current.CancellationToken));

        Assert.Equal(before, await Simulation.SettledCallsAsync(infrastructure));
    }

    [Fact]
    public async Task A_read_the_simulation_does_not_expect_or_no_token_is_unavailable()
    {
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(
            async () => await Reads().OpenOnAsync(new RepositoryName(Forge.AzureDevOps, "contoso/Payments/order-api"), TestContext.Current.CancellationToken))).Forge);
        Assert.Equal(Forge.AzureDevOps, (await Assert.ThrowsAsync<RepositoryUnavailableException>(async () => await AzureDevOpsAccess.None().PullRequestReads.OpenOnAsync(PaymentsContracts, TestContext.Current.CancellationToken))).Forge);
    }

    private IRepositoryPullRequestsGateway Reads() =>
        AzureDevOpsAccess.Of(Simulation.Url(infrastructure), Timeout, AzureDevOpsToken.FromFile(AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.ReadToken), "pat")).PullRequestReads;

    /// <summary>The gateway the hosts use, Azure DevOps reached with a token that may only read code.</summary>
    private IRepositoryPullRequestsGateway Composed()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
        [
            new("foundry:azure-devops:url", Simulation.Url(infrastructure).ToString()),
            new("foundry:azure-devops:token-path", AzureDevOpsSimulation.TokenFile(AzureDevOpsSimulation.ReadToken)),
        ]).Build();
        return new ServiceCollection().AddForgesModule(configuration).BuildServiceProvider().GetRequiredService<IRepositoryPullRequestsGateway>();
    }
}
