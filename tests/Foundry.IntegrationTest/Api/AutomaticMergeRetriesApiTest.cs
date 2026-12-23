using System.Net;
using Foundry.Api.Proposals;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The retries of the automatic merges (E4.3) in the running instance: a merge its forge was not ready for is looked at again
/// at each <c>foundry.automatic-merge.interval</c>, without anyone asking.
/// </summary>
public sealed class AutomaticMergeRetriesApiTest
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    // payments-team allows no automatic merge any more: the next look at the merge stops it.
    [Fact]
    public async Task A_merge_awaiting_its_forge_is_looked_at_again_at_the_interval_of_the_instance()
    {
        using var host = new RetryingHost("50ms");
        var id = await AwaitingAsync(host);

        Assert.Equal("stopped", await SettledAsync(host, id));
    }

    [Fact]
    public async Task A_merge_awaiting_its_forge_is_looked_at_again_after_a_restart()
    {
        var kept = Path.Combine(Path.GetTempPath(), "foundry-restarted-" + Guid.NewGuid().ToString("N"));
        try
        {
            string id;
            using (var before = new RetryingHost("PT0S", kept))
            {
                id = await AwaitingAsync(before);
            }

            using var after = new RetryingHost("50ms", kept);

            Assert.Equal("stopped", await SettledAsync(after, id));
        }
        finally
        {
            Directory.Delete(kept, recursive: true);
        }
    }

    [Fact]
    public async Task Switched_off_a_merge_awaits_for_good()
    {
        using var host = new RetryingHost("PT0S");
        var id = await AwaitingAsync(host);

        await Task.Delay(300, TestContext.Current.CancellationToken);

        Assert.Equal("awaiting", await StateAsync(host, id));
    }

    [Fact]
    public void Runs_every_two_minutes_unless_set() =>
        Assert.Equal(TimeSpan.FromMinutes(2), ProposalPurgeComposition.IntervalOf(
            new ConfigurationBuilder().Build(), AutomaticMergeComposition.Setting, AutomaticMergeComposition.StandardInterval));

    private static async Task<string> AwaitingAsync(RetryingHost host)
    {
        var id = await Proposals.Seed(host.Services);
        var pullRequest = new PullRequestLocation(
            new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "payments/order-api", "main"), new BranchName("foundry/7f3a9c2e")),
            new Uri("https://github.com/payments/order-api/pull/7"),
            new PullRequestPin("7", new MergeCommit("a1b2c3d")));
        await host.Services.GetRequiredService<IMergesOnForge>().SaveAsync(
            AutomaticMerge.Awaiting(new ProposalId(id), new TeamSpaceId(Proposals.TeamSpace), pullRequest, DateTimeOffset.UtcNow), TestContext.Current.CancellationToken);
        return id;
    }

    /// <summary>What the merge came to, once it awaits no more or the patience of the test ends.</summary>
    private static async Task<string?> SettledAsync(RetryingHost host, string id)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (await StateAsync(host, id) == "awaiting" && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        return await StateAsync(host, id);
    }

    private static async Task<string?> StateAsync(RetryingHost host, string id)
    {
        using var client = host.CreateClient();
        var (status, merge) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, $"/api/proposals/{id}/automatic-merge"));
        Assert.Equal(HttpStatusCode.OK, status);
        return merge.GetProperty("state").GetString();
    }

    /// <summary>An instance that retries at an interval, on a state of its own or in the folder a restart finds again.</summary>
    private sealed class RetryingHost(string interval, string? kept = null) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => kept is null
            ? new Dictionary<string, string> { [AutomaticMergeComposition.Setting] = interval }
            : new Dictionary<string, string> { [AutomaticMergeComposition.Setting] = interval, ["foundry.decisions.directory"] = kept };
    }
}
