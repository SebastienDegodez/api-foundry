using Foundry.Application.Proposal;

namespace Foundry.UnitTest.Proposal;

/// <summary>The identifier a pull request has from its address alone (#1207).</summary>
public sealed class PullRequestIdTests
{
    // The forge, the journals and the answer of the opening do not write the same address alike: a project of Azure DevOps may have a space.
    [Fact]
    public void An_address_written_with_or_without_its_spaces_escaped_gives_one_identifier()
    {
        var escaped = PullRequestId.Of(new Uri("https://dev.azure.com/contoso/Online%20Payments/_git/order-api/pullrequest/7"));

        Assert.Equal(escaped, PullRequestId.Of(new Uri("https://dev.azure.com/contoso/Online Payments/_git/order-api/pullrequest/7")));
        Assert.Matches("^[0-9a-f]{32}$", escaped.Value);
    }

    [Fact]
    public void Two_pull_requests_have_two_identifiers() =>
        Assert.NotEqual(PullRequestId.Of(new Uri("https://github.com/payments/order-api/pull/7")), PullRequestId.Of(new Uri("https://github.com/payments/order-api/pull/8")));
}
