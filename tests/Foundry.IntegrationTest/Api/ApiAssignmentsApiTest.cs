using System.Net;
using System.Text.Json;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The assignments of the APIs through the HTTP API (A4.1), on two replicas that share their files: what an administrator decides on one
/// holds at the next request on the other, before the repository of the API; an API open to partner companies is assigned once their
/// slugs are confirmed; and a journal nobody can read opens nothing.
/// </summary>
public sealed class ApiAssignmentsApiTest : IAsyncLifetime
{
    private const string Administrator = "foundry-admins";
    private const string Route = "/api/admin/api-assignments";

    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-api-assignments-api-");
    private Replica first = null!;
    private Replica second = null!;

    public async ValueTask InitializeAsync()
    {
        await new FileCatalogueStore(decisions.FullName).WriteAsync(InternalCatalogue.Of(
            [Imported("api-facture", "acme/checkout-api"), Imported("api-paiement", "acme/lost-api")], DateTimeOffset.UtcNow), Token);
        (first, second) = (new Replica(decisions.FullName), new Replica(decisions.FullName));
        await Send(HttpMethod.Post, "/api/admin/team-spaces", Administrator, new { space = "paiements", name = "Équipe Paiements" });
    }

    [Fact]
    public async Task An_API_without_owner_assigned_belongs_to_the_space_on_every_replica_and_withdrawn_to_nobody()
    {
        var (_, before) = await Send(HttpMethod.Get, Route, Administrator);
        var (assigned, held) = await AssignAsync("api-paiement");
        var owned = await OwnersAsync("api-paiement");
        var (withdrawn, left) = await Send(HttpMethod.Delete, Route + "?api=api-paiement", Administrator);

        Assert.Equal(["api-paiement ownerless ", "api-facture [\"checkout\"] "], Listed(before));
        Assert.Equal(["api-facture [\"checkout\"] ", "api-paiement [\"paiements\"] paiements"], Listed(held));
        Assert.Equal((HttpStatusCode.OK, """["paiements"]""", HttpStatusCode.OK, "[]"), (assigned, owned, withdrawn, await OwnersAsync("api-paiement")));
        Assert.Equal(["nadia: api-paiement paiements False", "nadia: api-paiement paiements True"], Told(left));
    }

    [Fact]
    public async Task An_assignment_comes_before_the_repository_of_the_API_which_owns_it_again_once_withdrawn()
    {
        var before = await OwnersAsync("api-facture");
        await AssignAsync("api-facture");
        var transferred = await OwnersAsync("api-facture");
        await Send(HttpMethod.Delete, Route + "?api=api-facture", Administrator);

        Assert.Equal(("""["checkout"]""", """["paiements"]""", """["checkout"]"""), (before, transferred, await OwnersAsync("api-facture")));
    }

    [Fact]
    public async Task An_API_open_to_a_partner_is_assigned_then_withdrawn_once_its_slug_is_confirmed_and_not_before()
    {
        await AssignAsync("api-paiement");
        await Send(HttpMethod.Post, "/api/admin/partner-companies", Administrator,
            new { name = "Lumen Bank", issuer = "https://id.lumenbank.example", administrator = "ana.silva@lumenbank.example" });
        await GiveInesAsync();
        var (opened, _) = await Send(HttpMethod.Put, "/api/portal/apis/api-paiement/partners/lumen-bank", "GRP-INES");

        var (asked, refusal) = await AssignAsync("api-paiement", space: "checkout");
        var (wrong, _) = await AssignAsync("api-paiement", ["nordia", null], "checkout");
        var (confirmed, held) = await AssignAsync("api-paiement", ["lumen-bank"], "checkout");
        var (unread, _) = await Send(HttpMethod.Delete, Route + "?api=api-paiement", Administrator);
        var (withdrawn, _) = await Send(HttpMethod.Delete, Route + "?api=api-paiement&confirmed=nordia&confirmed=lumen-bank", Administrator);

        Assert.Equal(HttpStatusCode.OK, opened);
        Assert.Equal((HttpStatusCode.Conflict, "ApiOpenToPartners", """["Lumen Bank"]"""), (asked, Proposals.Refusal(refusal), refusal.GetProperty("parameters").GetRawText()));
        Assert.Equal((HttpStatusCode.Conflict, HttpStatusCode.OK, HttpStatusCode.Conflict, HttpStatusCode.OK), (wrong, confirmed, unread, withdrawn));
        Assert.Contains("""[{"company":"lumen-bank","name":"Lumen Bank"}]""", held.GetProperty("apis").EnumerateArray().Select(api => api.GetProperty("partners").GetRawText()));
    }

    [Theory]
    [InlineData("GET", null, null)]
    [InlineData("PUT", "api-paiement", "paiements")]
    [InlineData("PUT", "ghost", "ghost")]
    [InlineData("DELETE", "api-paiement", null)]
    public async Task Who_does_not_administer_the_instance_gets_the_same_refusal_whatever_they_ask(string method, string? api, string? space)
    {
        await GiveInesAsync();

        var (status, refusal) = await Send(new HttpMethod(method), Route + (method == "DELETE" ? $"?api={api}" : ""), "GRP-INES", method == "PUT" ? new { api, space } : null);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("[]", await OwnersAsync("api-paiement"));
    }

    [Theory]
    [InlineData("api-inconnue", "paiements", HttpStatusCode.NotFound, "AssignedApiUnknown")]
    [InlineData(null, "paiements", HttpStatusCode.NotFound, "AssignedApiUnknown")]
    [InlineData("api-paiement", "ghost", HttpStatusCode.NotFound, "SpaceUnknown")]
    [InlineData("api-paiement", "Not A Space", HttpStatusCode.NotFound, "SpaceUnknown")]
    [InlineData("api-paiement", null, HttpStatusCode.NotFound, "SpaceUnknown")]
    [InlineData("api-facture", "paiements", HttpStatusCode.Conflict, "ApiAlreadyAssigned")]
    public async Task What_names_no_API_or_no_space_or_changes_nothing_is_refused(string? api, string? space, HttpStatusCode expected, string reason)
    {
        await AssignAsync("api-facture");

        var (status, refusal) = await Send(HttpMethod.Put, Route, Administrator, new { api, space });

        Assert.Equal((expected, reason), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("?api=api-facture")]
    [InlineData("?api=")]
    [InlineData("")]
    public async Task An_API_not_assigned_is_not_withdrawn(string query)
    {
        var (status, refusal) = await Send(HttpMethod.Delete, Route + query, Administrator);

        Assert.Equal((HttpStatusCode.NotFound, "ApiNotAssigned"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_journal_nobody_can_read_opens_no_right_and_leaves_the_catalogue_readable()
    {
        await AssignAsync("api-paiement");
        await File.AppendAllTextAsync(Path.Combine(decisions.FullName, ".access", "api-assignments.jsonl"), "{ torn\n", Token);

        var (listed, refusal) = await Send(HttpMethod.Get, Route, Administrator);
        var (assigned, _) = await AssignAsync("api-facture");
        var (spaces, _) = await Send(HttpMethod.Get, "/api/admin/team-spaces", Administrator);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ApiAssignmentsUnreadable", HttpStatusCode.ServiceUnavailable), (listed, Proposals.Refusal(refusal), assigned));
        Assert.Equal(("[]", "[]", HttpStatusCode.OK), (await OwnersAsync("api-paiement"), await OwnersAsync("api-facture"), spaces));
    }

    public ValueTask DisposeAsync()
    {
        first.Dispose();
        second.Dispose();
        decisions.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static CatalogueEntry Imported(string api, string repository) => new(new ServedApi(ApiIdentity.Of(api, "1.0.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Common(),
        new ImportOrigin(new ImportDate(null), new ImportRepositories(null, new ImportingRepositories([new RepositoryName(Forge.GitHub, repository)], [])))));

    private static IEnumerable<string> Listed(JsonElement held) => held.GetProperty("apis").EnumerateArray().Select(api =>
        $"{api.GetProperty("api")} {(api.GetProperty("ownerless").GetBoolean() ? "ownerless" : api.GetProperty("teams").GetRawText())} {api.GetProperty("assignedTo")}");

    private static IEnumerable<string> Told(JsonElement held) => held.GetProperty("decisions").EnumerateArray().Select(decision =>
        $"{decision.GetProperty("person")}: {decision.GetProperty("api")} {decision.GetProperty("space")} {decision.GetProperty("assigned")}");

    /// <summary>The teams of this API, as the search of the catalogue tells them on the second replica.</summary>
    private async Task<string> OwnersAsync(string api)
    {
        var (_, found) = await Send(HttpMethod.Get, $"/api/portal/search?q={api}", "paiements", null, second);
        return Assert.Single(found.GetProperty("results").EnumerateArray()).GetProperty("owner").GetProperty("teams").GetRawText();
    }

    /// <summary>The group of Inès administers paiements, and nothing else.</summary>
    private Task GiveInesAsync() => Send(HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", Administrator, new { kind = "group", name = "GRP-INES", role = "administrator" });

    private Task<(HttpStatusCode Status, JsonElement Body)> AssignAsync(string api, string?[]? confirmed = null, string space = "paiements") =>
        Send(HttpMethod.Put, Route, Administrator, new { api, space, confirmed });

    private Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null) => Send(method, route, groups, body, first);

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body, Replica replica)
    {
        using var client = replica.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }

    /// <summary>One replica of the instance, whose settings bind acme/checkout-api to checkout.</summary>
    private sealed class Replica(string decisions) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.decisions.directory"] = decisions,
            ["foundry.catalogue.projection-interval"] = "0",
            ["foundry.github.team-bindings"] = "checkout=acme/checkout-api",
        };
    }
}
