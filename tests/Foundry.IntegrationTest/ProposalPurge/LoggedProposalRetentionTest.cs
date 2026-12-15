using Foundry.Application.Shared;
using Foundry.Api.Proposals;
using Foundry.Application.Proposal;
using Microsoft.Extensions.Logging;

namespace Foundry.IntegrationTest.ProposalPurge;

public sealed class LoggedProposalRetentionTest
{
    [Fact]
    public void Logs_the_team_space_and_the_printable_failure_as_structured_values()
    {
        var logger = new CollectedLogger<LoggedProposalRetention>();

        new LoggedProposalRetention(logger).NotForgotten("payments-team", Printable.Of("config unreadable\nWarning forged entry"));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains(new KeyValuePair<string, object?>("TeamSpace", "payments-team"), entry.Values);
        Assert.Contains(entry.Values, value => value.Key == "Failure" && value.Value is string failure && !failure.Contains('\n'));
        Assert.Contains("payments-team", entry.Message);
        Assert.Contains("config unreadable", entry.Message);
        Assert.DoesNotContain('\n', entry.Message);
    }
}
