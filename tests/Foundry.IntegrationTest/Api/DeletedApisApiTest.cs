using System.Net;
using System.Text.RegularExpressions;
using Foundry.Api.Security;
using Foundry.IntegrationTest.Forges;
using Microsoft.Data.Sqlite;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The APIs deleted from the catalogue through the HTTP API (A2.9), in files and in SQLite. Every address of the portal that names an API
/// answers one deleted exactly as one that does not exist, to the administrator of its team as to that of the instance, and no list tells it;
/// everything reads as before once it is restored. What partners and signed-out readers get is in <see cref="ApisWithoutOwnerOutsideTest"/>.
/// </summary>
public sealed partial class DeletedApisApiTest : IDisposable
{
    private const string Api = DeletionsReplica.Api;
    private const string Unknown = "api-inconnue";

    private static readonly string[] Lumen = ["lumen-bank"];

    // What tells the names of the APIs, the administration of the deletions apart.
    private static readonly string[] Lists =
    [
        "/api/portal/catalogue?scope=all", "/api/portal/catalogue?scope=mine", "/api/portal/search?q=paiement", "/llms.txt", "/api/partner-decisions", "/api/consumer-notices",
        "/api/admin/api-assignments", "/api/admin/api-claims", "/api/api-claims", "/api/admin/team-spaces/paiements/api-rights", "/api/admin/sdk-repositories", "/api/audits", "/api/contracts/sources",
        "/api/portal/agents/team-context?team=paiements",
    ];

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-deleted-apis-");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_deleted_API_does_not_come_back_with_a_new_version_and_a_restored_one_is_as_it_was(string storage)
    {
        await using var replica = await StartedAsync(storage);

        await replica.DeleteThenRestoreAsync();
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_deletion_made_on_a_replica_holds_on_the_other_and_after_a_restart(string storage)
    {
        await using (var first = await StartedAsync(storage))
        {
            await using var second = Replica(storage);
            await second.ShownAsync();
            await first.DeleteAsync();
            Assert.Equal(["api-facture"], await second.ShownAsync());
        }

        await using var restarted = Replica(storage);

        Assert.Equal(["api-facture"], await restarted.ShownAsync());
    }

    [Fact]
    public async Task Every_address_of_a_deleted_API_answers_as_that_of_an_unknown_one()
    {
        await using var replica = await StartedAsync("file");
        var routes = await RoutesAsync();
        var reads = routes.Where(route => route.StartsWith("GET ", StringComparison.Ordinal)).ToArray();
        var before = await AnswersAsync(replica, reads, Api);
        Assert.InRange(before.Except(await AnswersAsync(replica, reads, Unknown)).Count(), 10, reads.Length);

        await replica.DeleteAsync();

        var deleted = await AnswersAsync(replica, routes, Api);
        Assert.Equal(await AnswersAsync(replica, routes, Unknown), deleted);
        Assert.DoesNotContain(deleted, answer => answer.Contains("InternalServerError", StringComparison.Ordinal) || answer.Contains("BadRequest", StringComparison.Ordinal));

        await replica.RestoreAsync();
        Assert.Equal(before, await AnswersAsync(replica, reads, Api));
    }

    [Fact]
    public async Task No_list_names_a_deleted_API()
    {
        await using var replica = await StartedAsync("file");
        await replica.SendAsync(HttpMethod.Put, "/api/admin/team-spaces/paiements/api-rights", AssignmentsReplica.Administrator, new { kind = "person", name = "karim@acme.example", api = Api, right = "modify" });
        var before = await AnswersAsync(replica, [.. Lists.Select(list => "GET " + list)], Unknown);
        Assert.InRange(before.Count(answer => answer.Contains(Api, StringComparison.Ordinal)), 7, Lists.Length);

        await replica.DeleteAsync();
        var after = await AnswersAsync(replica, [.. Lists.Select(list => "GET " + list)], Unknown);

        Assert.DoesNotContain(after, answer => answer.Contains(Api, StringComparison.Ordinal));
        await replica.RestoreAsync();
        Assert.Equal(before.Select(answer => answer.Contains(Api, StringComparison.Ordinal)),
            (await AnswersAsync(replica, [.. Lists.Select(list => "GET " + list)], Unknown)).Select(answer => answer.Contains(Api, StringComparison.Ordinal)));
    }

    // The tab of the SDK tells whether it is up to date (EP-007), the Administration which repository serves the API.
    [Fact]
    public async Task The_SDK_repository_of_a_deleted_API_is_named_nowhere_and_comes_back_with_it()
    {
        await using var replica = await StartedAsync("file");
        async Task<(string Listed, HttpStatusCode Tab)> ReadAsync() => (
            (await replica.AsAsync("nadia", HttpMethod.Get, "/api/admin/sdk-repositories")).Body.GetProperty("repositories").GetRawText(),
            (await replica.AsAsync("nadia", HttpMethod.Get, $"/api/portal/apis/{Api}/sdk-repositories")).Status);
        var before = await ReadAsync();

        await replica.DeleteAsync();
        var deleted = await ReadAsync();
        await replica.RestoreAsync();

        Assert.Contains(EnterpriseServer.SdkRepository, before.Listed, StringComparison.Ordinal);
        Assert.Equal((("[]", HttpStatusCode.NotFound), before), (deleted, await ReadAsync()));
    }

    [Theory]
    [InlineData("claire")]
    [InlineData("marc")]
    public async Task Who_does_not_administer_the_instance_neither_deletes_nor_restores_nor_reads_the_list(string person)
    {
        await using var replica = await StartedAsync("file");

        var deleted = await replica.DeleteAsync(person);
        var kept = await replica.ShownAsync();
        await replica.DeleteAsync();
        var restored = await replica.RestoreAsync(person);
        var listed = await replica.AsAsync(person, HttpMethod.Get, DeletionsReplica.Route);
        var unnamed = await replica.AsAsync(person, HttpMethod.Post, DeletionsReplica.Route, new { });

        Assert.All([deleted, restored, listed, unnamed], answer => Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (answer.Status, Proposals.Refusal(answer.Body))));
        Assert.Contains(Api, kept);
        Assert.DoesNotContain(Api, await replica.ShownAsync());
    }

    [Fact]
    public async Task While_the_journal_cannot_be_read_the_catalogue_is_told_unavailable_and_nothing_is_decided()
    {
        await using var replica = await StartedAsync("file");
        await replica.DeleteAsync();
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "file", ".catalogue", "api-deletions.jsonl"), "{ torn\n", TestContext.Current.CancellationToken);

        var catalogue = await replica.AsAsync("claire", HttpMethod.Get, "/api/portal/catalogue");
        var restored = await replica.RestoreAsync();
        var listed = await replica.AsAsync("nadia", HttpMethod.Get, DeletionsReplica.Route);

        Assert.All([catalogue, restored, listed], answer => Assert.Equal((HttpStatusCode.ServiceUnavailable, "DeletedApisUnreadable"), (answer.Status, Proposals.Refusal(answer.Body))));
    }

    /// <summary>A replica whose team spaces are in the folder of this test: a subscription is asked for, which writes in one.</summary>
    private AssignmentsReplica Replica(string storage) => new(folder.CreateSubdirectory(storage).FullName, new Dictionary<string, string>(PersonalTokenHost.StorageIn(folder.FullName, storage))
    {
        ["foundry.team-spaces.directory"] = folder.CreateSubdirectory("spaces").FullName,
    });

    private async Task<AssignmentsReplica> StartedAsync(string storage)
    {
        var replica = Replica(storage);
        await replica.SeedDeletableAsync();
        return replica;
    }

    /// <summary>Every operation the host serves whose address names an API of the portal, and those that are given one otherwise.</summary>
    private static async Task<string[]> RoutesAsync() =>
        [.. (await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "ApiContract", "served-operations.txt"), TestContext.Current.CancellationToken))
            .Where(line => line.Contains(" /api/portal/apis/{name}/", StringComparison.Ordinal) || line.Contains("/api/microcks/apis/{name}/{version}", StringComparison.Ordinal)),
        "GET /api/my-api-claims?api={name}", "POST /api/my-api-claims", "PUT /api/admin/api-assignments", "DELETE /api/admin/api-assignments?api={name}", "PUT /api/admin/team-spaces/paiements/api-rights",
        "PUT /api/admin/sdk-repositories/{name}/{language}"];

    /// <summary>What each operation answers about this API to who administers both its team and the instance: its status, its headers but the date, and its body, the name asked for and the instants left out.</summary>
    private static async Task<IReadOnlyList<string>> AnswersAsync(AssignmentsReplica replica, string[] routes, string api)
    {
        List<string> answers = [];
        using var client = replica.CreateClient();
        foreach (var route in routes)
        {
            var (method, path) = (route.Split(' ')[0], route.Split(' ')[1]);
            foreach (var (part, value) in new[] { ("{name}", api), ("{version}", "1.0.0"), ("{operation}", "GET%20%2Fsoldes"), ("{company}", "lumen-bank"), ("{guide}", "g1"), ("{language}", "csharp"), ("{example}", "nominal"), ("{owner}", "acme"), ("{organization}", "contoso"), ("{project}", "payments"), ("{repository}", "docs"), ("{commit}", new string('a', 40)) })
            {
                path = path.Replace(part, value, StringComparison.Ordinal);
            }

            path += (path.Contains('?', StringComparison.Ordinal) ? "&" : "?") + "operation=GET%20%2Fsoldes&forge=github&repository=acme%2Fpaiements-api&commit=" + new string('a', 40);
            using var request = Proposals.Request(new HttpMethod(method), path, "GRP-INES,foundry-admins", method is "GET" ? null : new
            {
                api,
                space = "checkout",
                kind = "person",
                name = "karim@acme.example",
                right = "modify",
                confirmed = Lumen,
                visibility = "private",
                address = "https://recette.acme.example",
                operation = "GET /soldes",
                masked = true,
                version = "1.0.0",
                servedUntil = "2027-06-30",
                explanation = "x",
                forge = "github",
                repository = "acme/sdk",
            });
            request.Headers.Add(TestIdentity.SubjectHeader, "ines");
            request.Headers.Add(TestIdentity.EmailHeader, "ines@acme.example");
            using var answer = await client.SendAsync(request, TestContext.Current.CancellationToken);
            var headers = answer.Headers.Concat(answer.Content.Headers).Where(header => header.Key is not ("Date" or "Content-Length" or "RateLimit"))
                .Select(header => $"{header.Key}: {string.Join(',', header.Value)}").Order(StringComparer.Ordinal);
            var body = await answer.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            answers.Add($"{route}\n{answer.StatusCode}\n{string.Join('\n', headers)}\n{Instant().Replace(body.Replace(api, "{0}", StringComparison.Ordinal), "now")}");
        }

        return answers;
    }

    [GeneratedRegex(@"\d{4}-\d\d-\d\dT[\d:.]+(?:Z|[+-]\d\d:\d\d)")]
    private static partial Regex Instant();
}
