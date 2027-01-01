using System.Net;
using Foundry.Api.Security;
using Microsoft.Data.Sqlite;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The claims on the APIs without owner through the HTTP API (A4.4, A4.5), in files and in SQLite: a team claims and takes back, an
/// administrator of the instance validates or refuses, and what they decided is there after a restart. Only a person signed in to the page does
/// any of it, and an API private to nobody left answers as one that does not exist.
/// </summary>
public sealed class ApiClaimsApiTest : IDisposable
{
    private const string Mine = ClaimsReplica.Mine;
    private const string Answers = ClaimsReplica.Answers;
    private const string Stock = ClaimsReplica.Stock;

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-api-claims-api-");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task Of_two_spaces_that_claim_an_API_the_one_validated_owns_it_after_a_restart_too(string storage)
    {
        await using (var replica = await StartedAsync(storage))
        {
            await replica.ValidateOneOfTwoAsync();
        }

        await using var restarted = Replica(storage);

        Assert.Equal((("validated", "nadia"), ("closedElsewhere", "paul"), "paiements"),
            (await restarted.StandingAsync("claire"), await restarted.StandingAsync("paul"), await restarted.AssignedToAsync()));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_claim_refused_then_one_taken_back_may_be_made_again(string storage)
    {
        await using var replica = await StartedAsync(storage);

        await replica.RefuseThenWithdrawAsync();
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_partners_the_API_is_open_to_are_confirmed_before_it_is_given(string storage)
    {
        await using var replica = await StartedAsync(storage);

        await replica.AskAboutThePartnersOfAClaimAsync();
    }

    [Fact]
    public async Task An_owner_received_otherwise_closes_the_claims_for_good()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");
        await replica.ClaimedAsync("paul");

        await replica.AssignAsync(Stock, space: "checkout");
        var closed = (await replica.StandingAsync("claire"), await replica.StandingAsync("paul"));
        await replica.SendAsync(HttpMethod.Delete, $"{AssignmentsReplica.Route}?api={Stock}", AssignmentsReplica.Administrator);
        var (late, _) = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/{id}/validation");

        Assert.Equal((("closedElsewhere", "claire"), ("closedAsYours", "paul")), closed);
        Assert.Equal((HttpStatusCode.NotFound, 0), (late, (await replica.WaitingAsync()).Count));
        Assert.Equal((null, null), await replica.StandingAsync("claire"));
    }

    [Fact]
    public async Task A_repository_attached_closes_the_claims_as_well()
    {
        await using var replica = await StartedAsync("file");
        await replica.ClaimedAsync("claire");

        var (attached, _) = await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/checkout/repositories", AssignmentsReplica.Administrator, new { forge = "github", repository = "acme/lost-api" });

        Assert.Equal((HttpStatusCode.OK, 0), (attached, (await replica.WaitingAsync()).Count));
        Assert.Equal(("closedElsewhere", "claire"), await replica.StandingAsync("claire"));
    }

    [Fact]
    public async Task A_reader_claims_and_withdraws_nothing_and_reads_how_the_claim_stands()
    {
        await using var replica = await StartedAsync("file");
        var (claimed, refusal) = await replica.AsAsync("marc", HttpMethod.Post, Mine, new { api = Stock });
        var id = await replica.ClaimedAsync("claire");

        var (withdrawn, kept) = await replica.AsAsync("marc", HttpMethod.Delete, $"{Mine}/{id}?api={Stock}");
        var (_, read) = await replica.AsAsync("marc", HttpMethod.Get, $"{Mine}?api={Stock}");

        Assert.Equal((HttpStatusCode.Forbidden, "ReaderMayNotChange"), (claimed, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.NotFound, "ApiClaimNotWaiting"), (withdrawn, Proposals.Refusal(kept)));
        Assert.Equal((false, false, "waiting"), (read.GetProperty("claimable").GetBoolean(), read.GetProperty("withdrawable").GetBoolean(), ClaimsReplica.Told(read)));
    }

    // An agent of the person, a call that does not come from the page, and an identity without address, as a pipeline's or a service account's.
    [Theory]
    [InlineData(TestIdentity.AgentSpaceHeader)]
    [InlineData(TestIdentity.IssuedAtHeader)]
    [InlineData(TestIdentity.EmailHeader)]
    public async Task Only_a_person_signed_in_to_the_page_claims_and_answers(string header)
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");
        await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/checkout/roles", AssignmentsReplica.Administrator, new { kind = "group", name = "GRP-ENTREPRISE", role = "contributor" });

        var claimed = await replica.AsAsync("paul", HttpMethod.Post, Mine, new { api = Stock }, request => NotThePerson(request, header, "checkout"));
        var withdrawn = await replica.AsAsync("claire", HttpMethod.Delete, $"{Mine}/{id}?api={Stock}", prepare: request => NotThePerson(request, header, "paiements"));
        var validated = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/{id}/validation", prepare: request => NotThePerson(request, header, "paiements"));
        var refused = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/{id}/refusal", prepare: request => NotThePerson(request, header, "paiements"));

        Assert.All([claimed, withdrawn, validated, refused], answer => Assert.Equal(HttpStatusCode.Forbidden, answer.Status));
        Assert.Equal("ClaimNeedsAPerson", Proposals.Refusal(claimed.Body));
        Assert.Equal(["api-paiement · paiements · claire"], await replica.WaitingAsync());
    }

    [Fact]
    public async Task An_API_private_without_owner_answers_as_one_that_does_not_exist()
    {
        await using var replica = await StartedAsync("file");
        await replica.HideAsync();

        var (hidden, refusal) = await replica.AsAsync("claire", HttpMethod.Post, Mine, new { api = Stock });
        var (unknown, same) = await replica.AsAsync("claire", HttpMethod.Post, Mine, new { api = "api-inconnue" });
        var (_, hiddenRead) = await replica.AsAsync("claire", HttpMethod.Get, $"{Mine}?api={Stock}");
        var (_, unknownRead) = await replica.AsAsync("claire", HttpMethod.Get, $"{Mine}?api=api-inconnue");

        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (hidden, unknown));
        Assert.Equal(refusal.GetRawText().Replace(Stock, "api-inconnue", StringComparison.Ordinal), same.GetRawText());
        Assert.Equal((unknownRead.GetRawText(), """{"claimable":false,"withdrawable":false,"claim":null}"""), (hiddenRead.GetRawText(), unknownRead.GetRawText()));
    }

    [Fact]
    public async Task What_has_an_owner_or_no_name_is_not_claimed_and_who_does_not_administer_answers_nothing()
    {
        await using var replica = await StartedAsync("file");
        var id = await replica.ClaimedAsync("claire");

        var (owned, taken) = await replica.AsAsync("claire", HttpMethod.Post, Mine, new { api = "api-facture" });
        var (unnamed, none) = await replica.AsAsync("claire", HttpMethod.Post, Mine, new { });
        var (listed, refusal) = await replica.AsAsync("claire", HttpMethod.Get, Answers);
        var (validated, _) = await replica.AsAsync("claire", HttpMethod.Post, $"{Answers}/{id}/validation");
        var (unreadable, gone) = await replica.AsAsync("nadia", HttpMethod.Post, $"{Answers}/none/refusal");

        Assert.Equal((HttpStatusCode.Conflict, "ClaimedApiOwned"), (owned, Proposals.Refusal(taken)));
        Assert.Equal((HttpStatusCode.NotFound, "ClaimedApiUnknown"), (unnamed, Proposals.Refusal(none)));
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator", HttpStatusCode.Forbidden), (listed, Proposals.Refusal(refusal), validated));
        Assert.Equal((HttpStatusCode.NotFound, "ApiClaimNotWaiting"), (unreadable, Proposals.Refusal(gone)));
    }

    [Theory]
    [InlineData(Mine)]
    [InlineData(Mine + "/closed")]
    public async Task A_reading_route_that_is_about_one_API_names_it_when_it_is_left_out(string route)
    {
        await using var replica = await StartedAsync("file");

        var (status, refusal) = await replica.AsAsync("claire", HttpMethod.Get, route);

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest", "api"),
            (status, Proposals.Refusal(refusal), refusal.GetProperty("parameters").EnumerateArray().Single().GetString()));
    }

    [Fact]
    public async Task A_line_nobody_can_read_stops_the_claims_and_leaves_the_assignments()
    {
        await using var replica = await StartedAsync("file");
        await replica.ClaimedAsync("claire");
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "file", ".access", "api-claims.jsonl"), "{\"step\":\"forgotten\"}\n", TestContext.Current.CancellationToken);

        var (status, refusal) = await replica.AsAsync("nadia", HttpMethod.Get, Answers);
        var (assigned, _) = await replica.AssignAsync(Stock);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ApiClaimsUnreadable", HttpStatusCode.OK), (status, Proposals.Refusal(refusal), assigned));
    }

    /// <summary>The same call without what makes it the person's own, or by their agent for this space.</summary>
    private static void NotThePerson(HttpRequestMessage request, string header, string space)
    {
        request.Headers.Add(CallerTeamSpace.Header, space);
        if (!request.Headers.Remove(header))
        {
            request.Headers.Add(header, space);
        }
    }

    private async Task<AssignmentsReplica> StartedAsync(string storage)
    {
        var replica = Replica(storage);
        await replica.SeedClaimsAsync();
        return replica;
    }

    /// <summary>A replica whose state is in files, or in the SQLite database of this test.</summary>
    private AssignmentsReplica Replica(string storage) => new(folder.CreateSubdirectory(storage).FullName, PersonalTokenHost.StorageIn(folder.FullName, storage));
}
