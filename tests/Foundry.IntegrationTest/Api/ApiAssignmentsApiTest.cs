using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The assignments of the APIs through the HTTP API (A4.1), on two replicas that share their files: what an administrator decides on one
/// holds at the next request on the other, before the repository of the API; an API open to partner companies is assigned once their
/// slugs are confirmed; the rights given on it alone are withdrawn; and a journal nobody can read opens nothing.
/// </summary>
public sealed class ApiAssignmentsApiTest : IAsyncLifetime
{
    private const string Administrator = AssignmentsReplica.Administrator;
    private const string Route = AssignmentsReplica.Route;

    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-api-assignments-api-");
    private AssignmentsReplica first = null!;
    private AssignmentsReplica second = null!;

    public async ValueTask InitializeAsync()
    {
        (first, second) = (new AssignmentsReplica(decisions.FullName), new AssignmentsReplica(decisions.FullName));
        await first.SeedAsync();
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

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_API_open_to_a_partner_is_assigned_then_withdrawn_once_its_slug_is_confirmed_and_not_before(string storage) =>
        await OnAsync(storage, replica => replica.AskAboutThePartnersAsync());

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_right_given_on_the_API_alone_is_withdrawn_once_it_is_assigned_to_another_space(string storage) =>
        await OnAsync(storage, replica => replica.WithdrawTheRightGivenOnTheApiAloneAsync());

    [Theory]
    [InlineData("GET", null, null)]
    [InlineData("PUT", "api-paiement", "paiements")]
    [InlineData("PUT", "ghost", "ghost")]
    [InlineData("PUT", null, null)]
    [InlineData("DELETE", "api-paiement", null)]
    public async Task Who_does_not_administer_the_instance_gets_the_same_refusal_whatever_they_ask(string method, string? api, string? space)
    {
        await first.GiveInesAsync();

        var (status, refusal) = await Send(new HttpMethod(method), Route + (method == "DELETE" ? $"?api={api}" : ""), "GRP-INES", method == "PUT" ? new { api, space } : null);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("[]", await OwnersAsync("api-paiement"));
    }

    [Theory]
    [InlineData("api-inconnue", "paiements", HttpStatusCode.NotFound, "AssignedApiUnknown")]
    [InlineData(null, "paiements", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("api-paiement", "ghost", HttpStatusCode.NotFound, "SpaceUnknown")]
    [InlineData("api-paiement", "Not A Space", HttpStatusCode.NotFound, "SpaceUnknown")]
    [InlineData("api-paiement", null, HttpStatusCode.BadRequest, "MalformedRequest")]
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
        SqliteConnection.ClearAllPools();
        decisions.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static IEnumerable<string> Listed(JsonElement held) => held.GetProperty("apis").EnumerateArray().Select(api =>
        $"{api.GetProperty("api")} {(api.GetProperty("ownerless").GetBoolean() ? "ownerless" : api.GetProperty("teams").GetRawText())} {api.GetProperty("assignedTo")}");

    private static IEnumerable<string> Told(JsonElement held) => held.GetProperty("decisions").EnumerateArray().Select(decision =>
        $"{decision.GetProperty("person")}: {decision.GetProperty("api")} {decision.GetProperty("space")} {decision.GetProperty("assigned")}");

    /// <summary>The teams of this API, as the search of the catalogue tells them on the second replica.</summary>
    private async Task<string> OwnersAsync(string api)
    {
        var (_, found) = await second.SendAsync(HttpMethod.Get, $"/api/portal/search?q={api}", "paiements");
        return Assert.Single(found.GetProperty("results").EnumerateArray()).GetProperty("owner").GetProperty("teams").GetRawText();
    }

    /// <summary>The journey, on the first replica, or on one that keeps its state in a SQLite database of its own.</summary>
    private async Task OnAsync(string storage, Func<AssignmentsReplica, Task> journey)
    {
        if (storage == "file")
        {
            await journey(first);
            return;
        }

        await using var replica = new AssignmentsReplica(decisions.CreateSubdirectory(storage).FullName,
            new Dictionary<string, string> { ["foundry.storage.mode"] = storage, ["foundry.storage.sqlite.path"] = SqliteState() });
        await replica.SeedAsync();
        await journey(replica);
    }

    /// <summary>A SQLite database holding the schema of the chart's schema project.</summary>
    private string SqliteState()
    {
        var path = Path.Combine(decisions.FullName, "state.db");
        using var database = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
        database.Open();
        using var schema = database.CreateCommand();
        schema.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "StateStorage", "schema", "sqlite", "schema.sql"));
        schema.ExecuteNonQuery();
        return path;
    }

    private Task<(HttpStatusCode Status, JsonElement Body)> AssignAsync(string api) => first.AssignAsync(api);

    private Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null) => first.SendAsync(method, route, groups, body);
}
