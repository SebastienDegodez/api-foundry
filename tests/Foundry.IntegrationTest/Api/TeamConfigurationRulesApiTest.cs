using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The team's rules of its <c>.foundry/config.yaml</c>, as the review routes of the host read them in production (E4.3,
/// E1.13): <c>confidenceThreshold</c>, <c>autoAccept</c> and <c>autoMerge</c>, read from the test team folders on disk,
/// no double. A team folder that writes none of them keeps the defaults: 0.80, nothing automatic.
/// </summary>
public sealed class TeamConfigurationRulesApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Theory]
    [InlineData("confidence-team", "0.96", false)]
    [InlineData("confidence-invalid-team", "0.80", true)]
    [InlineData(Proposals.TeamSpace, "0.80", false)]
    public async Task A_review_holds_its_items_against_the_threshold_the_team_writes(string teamSpace, string threshold, bool invalid)
    {
        var id = await Proposals.Seed(host.Services, teamSpace);

        var (status, proposal) = await Send($"/api/proposals/{id}", teamSpace);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal((threshold, invalid), (proposal.GetProperty("threshold").GetString(), proposal.GetProperty("thresholdInvalid").GetBoolean()));
    }

    [Theory]
    [InlineData("auto-accept-team", true, false)]
    [InlineData("auto-merge-team", true, true)]
    [InlineData("confidence-team", false, false)]
    public async Task The_decisions_say_whether_the_team_lets_Foundry_accept_and_merge_on_its_own(string teamSpace, bool acceptance, bool merge)
    {
        var (status, journal) = await Send("/api/decisions", teamSpace);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal((acceptance, merge), (journal.GetProperty("automaticAcceptance").GetBoolean(), journal.GetProperty("automaticMerge").GetBoolean()));
    }

    [Fact]
    public async Task A_review_says_the_team_lets_Foundry_accept_on_its_own()
    {
        var id = await Proposals.Seed(host.Services, "auto-accept-team");

        var (_, proposal) = await Send($"/api/proposals/{id}", "auto-accept-team");

        Assert.Equal("0.90", proposal.GetProperty("threshold").GetString());
        Assert.True(proposal.GetProperty("automaticAcceptance").GetBoolean());
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(string route, string teamSpace)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, route, teamSpace);
        return await Proposals.SendAsync(client, request);
    }
}
