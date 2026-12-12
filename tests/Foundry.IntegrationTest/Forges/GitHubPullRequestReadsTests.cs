using System.Globalization;
using Foundry.Application.Shared.Design;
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
    public void Tells_what_became_of_a_pull_request(int number, PullRequestState state, string? mergedAt) =>
        Assert.Equal(new PullRequestOutcome(state, mergedAt is null ? null : DateTimeOffset.Parse(mergedAt, CultureInfo.InvariantCulture)),
            Reads().OutcomeOf(PaymentsContracts, number));

    [Theory]
    [InlineData(44)]
    [InlineData(45)]
    public void A_state_not_foreseen_or_a_merge_without_its_date_gives_no_outcome(int number) =>
        Assert.Null(Reads().OutcomeOf(PaymentsContracts, number));

    private IRepositoryPullRequestsGateway Reads() =>
        GitHubAccess.Of(GitHubSimulation.Simulation.Url(infrastructure), Timeout, GitHubAppKey.FromFile(GitHubSimulation.AppId, GitHubAppKeys.Pkcs1File())).PullRequestReads;
}
