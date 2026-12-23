using Foundry.Api.Proposals;
using Foundry.IntegrationTest.ProposalPurge;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.Api;

public sealed class LoggedAutomaticMergesTest
{
    [Fact]
    public void Logs_the_proposal_and_the_failure_as_structured_printable_values()
    {
        var logger = new CollectedLogger<LoggedAutomaticMerges>();

        new LoggedAutomaticMerges(logger).AwaitsNextRetry("7f3a9c2e", "the forge\nis unreachable");

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(new KeyValuePair<string, object?>("Proposal", "7f3a9c2e"), entry.Values);
        Assert.DoesNotContain("\n", Assert.IsType<string>(entry.Values.Single(value => value.Key == "Failure").Value), StringComparison.Ordinal);
    }
}
