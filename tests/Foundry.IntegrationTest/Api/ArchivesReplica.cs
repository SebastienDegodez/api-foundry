using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The archiving of the team spaces (A2.2) on one <see cref="AssignmentsReplica"/>: Claire contributes to paiements, which owns no API and claims
/// api-paiement, and Paul, of checkout, asks to join it. The journey below reads the same in every storage mode.
/// </summary>
internal static class ArchivesReplica
{
    internal const string Route = "/api/admin/archived-team-spaces";
    internal const string Archived = "paiements";

    private const string Closing = "livraison";
    private const string Repository = "acme/partage-api";
    private const string Joining = "/api/my-join-requests";

    internal static Task<(HttpStatusCode Status, JsonElement Body)> ArchiveAsync(this AssignmentsReplica replica, string person = "nadia", string? space = Archived) =>
        replica.AsAsync(person, HttpMethod.Post, Route, new { space });

    internal static Task<(HttpStatusCode Status, JsonElement Body)> ReopenAsync(this AssignmentsReplica replica, string person = "nadia", string space = Archived) =>
        replica.AsAsync(person, HttpMethod.Delete, $"{Route}?space={space}");

    /// <summary>The team spaces this person reads as theirs, and what they are there.</summary>
    internal static async Task<string> SpacesOfAsync(this AssignmentsReplica replica, string person)
    {
        var (status, mine) = await replica.AsAsync(person, HttpMethod.Get, "/api/my-team-spaces");
        Assert.Equal(HttpStatusCode.OK, status);
        return mine.GetProperty("spaces").GetRawText();
    }

    /// <summary>
    /// AC-01, AC-02 and AC-03: a space that owns an API is not archived; one that owns none is, its members see it no more, what it asked and what
    /// was asked of it closes for good, and nothing is decided in it; restored, its members are as they were.
    /// </summary>
    internal static async Task ArchiveThenRestoreAsync(this AssignmentsReplica replica)
    {
        await replica.SeedClaimsAsync();
        await replica.ClaimedAsync("claire");
        await replica.AsAsync("paul", HttpMethod.Post, Joining, new { space = Archived });
        await replica.AttachAsync(Archived);
        var before = await replica.SpacesOfAsync("claire");

        var (owning, owned) = await replica.ArchiveAsync(space: "checkout");
        var (archived, list) = await replica.ArchiveAsync();

        Assert.Equal((HttpStatusCode.Conflict, "SpaceOwnsOneApi", """["1","api-facture","0"]"""), (owning, Proposals.Refusal(owned), owned.GetProperty("parameters").GetRawText()));
        var held = Assert.Single(list.GetProperty("spaces").EnumerateArray());
        Assert.Equal((HttpStatusCode.OK, Archived, "Équipe Paiements", "nadia"),
            (archived, held.GetProperty("space").GetString(), held.GetProperty("name").GetString(), held.GetProperty("person").GetString()));
        Assert.Equal((Archived, true, "nadia"), Told(list));
        Assert.Contains("\"changeable\":true", before, StringComparison.Ordinal);
        Assert.Equal("[]", await replica.SpacesOfAsync("claire"));
        await replica.ReadsClosedAsync(1, "closed");
        foreach (var kept in new[] { "roles", "api-rights" })
        {
            var (consulted, _) = await replica.SendAsync(HttpMethod.Get, $"/api/admin/team-spaces/{Archived}/{kept}", AssignmentsReplica.Administrator);
            Assert.Equal(HttpStatusCode.OK, consulted);
        }

        var refusals = new[]
        {
            await replica.AssignAsync(ClaimsReplica.Stock),
            await replica.SendAsync(HttpMethod.Put, $"/api/admin/team-spaces/{Archived}/roles", AssignmentsReplica.Administrator, new { kind = "person", name = "karim@acme.example", role = "reader" }),
            await replica.SendAsync(HttpMethod.Post, "/api/admin/team-spaces", AssignmentsReplica.Administrator, new { space = Archived, name = "Un autre" }),
            await replica.SendAsync(HttpMethod.Put, $"/api/admin/team-spaces/{Archived}", AssignmentsReplica.Administrator, new { name = "Un autre" }),
            await replica.AttachAsync(Archived),
            await replica.SendAsync(HttpMethod.Delete, $"/api/admin/team-spaces/{Archived}/repositories?forge=github&repository={Repository}", AssignmentsReplica.Administrator),
            await replica.ArchiveAsync(),
        };
        Assert.Equal(["SpaceArchived", "SpaceArchived", "SpaceIdentifierTaken", "SpaceArchived", "SpaceArchived", "SpaceArchived", "SpaceAlreadyArchived"], refusals.Select(refused => Proposals.Refusal(refused.Body)));

        var (_, open) = await replica.SendAsync(HttpMethod.Get, "/api/admin/team-spaces", AssignmentsReplica.Administrator);
        Assert.DoesNotContain(open.GetProperty("spaces").EnumerateArray(), space => space.GetString() == Archived);
        Assert.DoesNotContain(open.GetProperty("names").EnumerateArray(), named => named.GetProperty("space").GetString() == Archived);

        var (noted, asked) = await replica.AttachAsync("checkout");
        var (attached, _) = await replica.AttachAsync("checkout", Archived);
        Assert.Equal((HttpStatusCode.Conflict, "RepositoryNotedByArchived", """["paiements"]""", HttpStatusCode.OK),
            (noted, Proposals.Refusal(asked), asked.GetProperty("parameters").GetRawText(), attached));

        var (restored, left) = await replica.ReopenAsync();
        var (twice, late) = await replica.ReopenAsync();

        Assert.Equal((HttpStatusCode.OK, "[]", HttpStatusCode.NotFound, "SpaceNotArchived"), (restored, left.GetProperty("spaces").GetRawText(), twice, Proposals.Refusal(late)));
        Assert.Equal((Archived, false, "nadia"), Told(left));
        Assert.Equal($$"""[{"forge":"github","repository":"{{Repository}}","spaces":["checkout"]}]""", left.GetProperty("shared").GetRawText());
        Assert.Equal(before, await replica.SpacesOfAsync("claire"));
        await replica.ReadsClosedAsync(0, null);
    }

    /// <summary>
    /// A4.6 and A2.2: Yann, of livraison, validates the claim of paiements for another team only while his space is open; the claim livraison
    /// makes closes with it, for good, and no longer stands beside that of paiements, which Paul then validates.
    /// </summary>
    internal static async Task CountNoArchivedSpaceAsAnotherTeamAsync(this AssignmentsReplica replica)
    {
        await replica.SeedClaimsAsync();
        await replica.SendAsync(HttpMethod.Post, "/api/admin/team-spaces", AssignmentsReplica.Administrator, new { space = Closing, name = "Équipe Livraison" });
        await replica.GiveAsync("yann", Closing, "contributor");
        var id = await replica.ClaimedAsync("claire");

        var open = await replica.ToValidateAsync("yann");
        await replica.ArchiveAsync(space: Closing);
        var closed = await replica.ToValidateAsync("yann");
        var (forbidden, refusal) = await replica.ValidateAsOtherAsync("yann", id);
        await replica.ReopenAsync(space: Closing);

        Assert.Equal(["api-paiement · paiements · "], open);
        Assert.Empty(closed);
        Assert.Equal((HttpStatusCode.Forbidden, "OtherTeamNeeded", null), (forbidden, Proposals.Refusal(refusal), await replica.AssignedToAsync()));
        Assert.Equal(open, await replica.ToValidateAsync("yann"));

        var theirs = await replica.ClaimedAsync("yann");
        var several = await replica.ToValidateAsync("paul");
        await replica.ArchiveAsync(space: Closing);
        var alone = await replica.ToValidateAsync("paul");
        await replica.ReopenAsync(space: Closing);
        var (gone, late) = await replica.ValidateAsOtherAsync("paul", theirs);
        var (validated, _) = await replica.ValidateAsOtherAsync("paul", id);

        Assert.Equal(["api-paiement · paiements · SeveralTeamsClaim", "api-paiement · livraison · SeveralTeamsClaim"], several);
        Assert.Equal(open, alone);
        Assert.Equal((HttpStatusCode.NotFound, "ApiClaimNotWaiting"), (gone, Proposals.Refusal(late)));
        Assert.Equal((HttpStatusCode.OK, "paiements"), (validated, await replica.AssignedToAsync()));
    }

    private static Task<(HttpStatusCode Status, JsonElement Body)> AttachAsync(this AssignmentsReplica replica, string space, params string[] confirmed) =>
        replica.SendAsync(HttpMethod.Put, $"/api/admin/team-spaces/{space}/repositories", AssignmentsReplica.Administrator, new { forge = "github", repository = Repository, confirmed });

    private static (string?, bool, string?) Told(JsonElement list)
    {
        var last = list.GetProperty("decisions")[0];
        return (last.GetProperty("space").GetString(), last.GetProperty("archived").GetBoolean(), last.GetProperty("person").GetString());
    }

    /// <summary>How many claims closed with their space Claire reads, how the request of Paul stands, and that nobody has either to answer.</summary>
    private static async Task ReadsClosedAsync(this AssignmentsReplica replica, int claims, string? standing)
    {
        var (_, closed) = await replica.AsAsync("claire", HttpMethod.Get, $"{ClaimsReplica.Mine}/closed?api={ClaimsReplica.Stock}");
        var (_, joining) = await replica.AsAsync("paul", HttpMethod.Get, Joining);
        var (_, asked) = await replica.AsAsync("nadia", HttpMethod.Get, "/api/admin/join-requests");
        var request = joining.GetProperty("spaces").EnumerateArray().Single(space => space.GetProperty("space").GetString() == Archived).GetProperty("request");

        Assert.Equal(Enumerable.Repeat((Archived, "claire"), claims), closed.GetProperty("claims").EnumerateArray().Select(claim => (claim.GetProperty("space").GetString()!, claim.GetProperty("person").GetString()!)));
        Assert.Equal(standing, request is { ValueKind: JsonValueKind.Object } ? request.GetProperty("standing").GetString() : null);
        Assert.Equal((0, 0), ((await replica.WaitingAsync()).Count, asked.GetProperty("requests").GetArrayLength()));
    }
}
