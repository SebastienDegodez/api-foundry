using System.Net;
using Foundry.IntegrationTest.Traffic;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The values a team space's traffic proposes to its dictionaries through the host (EP-014-S02, E4.7): a real protobuf
/// export to the OTLP receiver with the token of values-team, its team folder read on disk
/// (<c>team-spaces/values-team</c>, never written). A value observed in three calls is proposed to <c>order-status.csv</c>
/// with its count and its promotion previewed as one line added, then discarded for good in the team's memory journal;
/// another team space neither sees, promotes nor discards it.
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class TeamSpaceDictionaryProposalsApiTest(OtlpHost host)
{
    private const string ValuesToken = "fdy_v4lu35v4lu35v4lu35";

    [Fact]
    public async Task A_value_observed_in_three_calls_is_proposed_previewed_then_discarded_for_good()
    {
        await Exported();

        using var listed = await host.SendAsync(HttpMethod.Get, "/api/dictionary-proposals", "values-team");
        using var preview = await host.SendAsync(HttpMethod.Post, "/api/team-folder/dictionary-value/preview", "values-team",
            new { field = "order.status", value = "SHIPPED" }, "fr");
        // #1206: this host has no forge, and what the pull request would do is told all the same
        using var tried = await host.SendAsync(HttpMethod.Post, "/api/team-folder/dictionary-value/pull-request?dryRun=true", "values-team",
            new { field = "order.status", value = "SHIPPED", repository = "payments/order-api", @base = "main" }, "fr");
        using var discard = await host.SendAsync(HttpMethod.Post, "/api/dictionary-proposals/discard", "values-team",
            new { field = "order.status", value = "SHIPPED" });

        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        Assert.Equal("""{"proposed":[{"field":"order.status","value":"SHIPPED","observations":3,"dictionary":"order-status.csv"}],"threshold":2}""", await listed.TextAsync());
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        var change = await preview.JsonAsync();
        Assert.Equal((".foundry/dictionaries/order-status.csv", 1, "Modifier .foundry/dictionaries/order-status.csv"),
            (change.GetProperty("path").GetString(), change.GetProperty("addedLines").GetInt32(), change.GetProperty("title").GetString()));
        Assert.Equal((HttpStatusCode.OK, await preview.TextAsync()), (tried.StatusCode, await tried.TextAsync()));
        Assert.Equal(HttpStatusCode.OK, discard.StatusCode);
        Assert.Equal(0, (await discard.JsonAsync()).GetProperty("proposed").GetArrayLength());
    }

    [Fact]
    public async Task Another_team_space_neither_sees_nor_promotes_nor_discards_the_values_of_this_one()
    {
        await Exported();

        using var listed = await host.SendAsync(HttpMethod.Get, "/api/dictionary-proposals", "claims-team");
        using var preview = await host.SendAsync(HttpMethod.Post, "/api/team-folder/dictionary-value/preview", "claims-team",
            new { field = "order.status", value = "SHIPPED" });
        using var discard = await host.SendAsync(HttpMethod.Post, "/api/dictionary-proposals/discard", "claims-team",
            new { field = "order.status", value = "SHIPPED" });

        Assert.Equal(0, (await listed.JsonAsync()).GetProperty("proposed").GetArrayLength());
        await preview.AssertRefusedAsync(HttpStatusCode.NotFound, "ObservedValueNotFound");
        await discard.AssertRefusedAsync(HttpStatusCode.NotFound, "ObservedValueNotFound");
    }

    /// <summary>values-team's Collector exported three reads of a shipped order, once for this host.</summary>
    private async Task Exported()
    {
        if (ReceivedTraffic.Exchanges(host, "values-team") > 0)
        {
            return;
        }

        var shipped = Enumerable.Range(1, 3).Select(order => new ServerCall("GET", "/orders/" + order, 200, """{"order":{"status":"SHIPPED"}}"""));
        Assert.Equal(HttpStatusCode.OK, (await ExportAsync(host, ValuesToken, Export(shipped, 0))).StatusCode);
    }
}
