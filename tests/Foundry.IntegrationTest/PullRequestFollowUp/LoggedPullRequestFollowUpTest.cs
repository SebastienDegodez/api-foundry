using Foundry.Api.Proposals;
using Foundry.IntegrationTest.ProposalPurge;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.PullRequestFollowUp;

public sealed class LoggedPullRequestFollowUpTest
{
    [Fact]
    public void Logs_the_team_space_the_pull_request_and_the_failure_as_structured_values()
    {
        var logger = new CollectedLogger<LoggedPullRequestFollowUp>();

        new LoggedPullRequestFollowUp(logger).NotFollowed("payments-team", "https://github.com/paiements/acme-payments/pull/482", "the forge is unreachable");

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(new KeyValuePair<string, object?>("TeamSpace", "payments-team"), entry.Values);
        Assert.Contains(new KeyValuePair<string, object?>("PullRequest", "https://github.com/paiements/acme-payments/pull/482"), entry.Values);
        Assert.Contains(new KeyValuePair<string, object?>("Failure", "the forge is unreachable"), entry.Values);
    }
}
