using Foundry.Application.Catalogue;
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.GitHub;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Forges;

/// <summary>
/// What became of a pull request of a repository bound to a team space, read on GitHub as the GitHub App (FR-301),
/// against GitHub simulated by a real Microcks in a container (<see cref="GitHubSimulation"/>, PRD §11 Tests): open,
/// merged on its <c>merged_at</c>, closed without a merge; none for another state, or merged without a date.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GitHubPullRequestReadsTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly RepositoryName PaymentsContracts = new(Forge.GitHub, "acme/payments-contracts");

    [Theory]
    [InlineData(42, PullRequestState.Open, null)]
    [InlineData(40, PullRequestState.Merged, "2026-12-10T14:05:00Z")]
    [InlineData(41, PullRequestState.Closed, null)]
    public async Task Tells_what_became_of_a_pull_request(int number, PullRequestState state, string? mergedAt) =>
        Assert.Equal(new PullRequestOutcome(state, mergedAt is null ? null : DateTimeOffset.Parse(mergedAt, CultureInfo.InvariantCulture)),
            await Reads().OutcomeOfAsync(PaymentsContracts, number, TestContext.Current.CancellationToken));

    [Theory]
    [InlineData(44)]
    [InlineData(45)]
    public async Task A_state_not_foreseen_or_a_merge_without_its_date_gives_no_outcome(int number) =>
        Assert.Null(await Reads().OutcomeOfAsync(PaymentsContracts, number, TestContext.Current.CancellationToken));

    [Fact]
    public async Task Tells_what_became_of_a_pull_request_asynchronously_as_the_synchronous_read_does()
    {
        var token = TestContext.Current.CancellationToken;

        Assert.Equal(new PullRequestOutcome(PullRequestState.Open, null), await Reads().OutcomeOfAsync(PaymentsContracts, 42, token));
        Assert.Equal(new PullRequestOutcome(PullRequestState.Merged, DateTimeOffset.Parse("2026-12-10T14:05:00Z", CultureInfo.InvariantCulture)),
            await Reads().OutcomeOfAsync(PaymentsContracts, 40, token));
        Assert.Null(await Reads().OutcomeOfAsync(PaymentsContracts, 44, token));
    }

    [Fact]
    public async Task Lists_the_open_pull_requests_and_their_contracts_asynchronously_as_the_synchronous_reads_do()
    {
        var token = TestContext.Current.CancellationToken;
        var open = await Reads().OpenOnAsync(PaymentsContracts, token);

        Assert.Equal(await Reads().OpenOnAsync(PaymentsContracts, TestContext.Current.CancellationToken), open);
        // EP-003-S03: the branch each one targets, from which the replay of its version starts.
        Assert.Equal(["main"], open.Select(pullRequest => pullRequest.Base));
        foreach (var pullRequest in open)
        {
            Assert.Equal(await Reads().ContractsOfAsync(PaymentsContracts, pullRequest, TestContext.Current.CancellationToken), await Reads().ContractsOfAsync(PaymentsContracts, pullRequest, token));
        }
    }

    private IRepositoryPullRequestsGateway Reads() =>
        GitHubAccess.Of(GitHubSimulation.Simulation.Url(infrastructure), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).PullRequestReads;
}
