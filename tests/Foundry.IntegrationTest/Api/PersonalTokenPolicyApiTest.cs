using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What the instance allows its personal tokens, through the HTTP API (A6.2), on two replicas that share their state, in files and in SQLite:
/// Nadia, who administers the instance, shortens them, withdraws a permission and closes them; Karim holds a token created before.
/// </summary>
public sealed class PersonalTokenPolicyApiTest : IDisposable
{
    private const string Mine = PersonalTokenHost.Route;
    private const string Policy = "/api/admin/personal-token-policy";
    private const string Catalogue = "/api/portal/catalogue?scope=mine";
    private const string Admins = "foundry-admins";
    private const string Widest = """{"open":true,"longestDays":90,"permissions":["reading","generation","proposal"]}""";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-token-policy-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private readonly List<PersonalTokenHost> replicas = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        replicas.ForEach(replica => replica.Dispose());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    // #1070: the read comes by pages, the rest of the answer on each; the answer to a decision holds every decision.
    [Fact]
    public async Task The_decisions_come_by_pages()
    {
        var replica = await StartedAsync(Modes.First().Data);
        await DecideAsync(replica, new { longestDays = 7 });
        var (_, decided) = await DecideAsync(replica, new { longestDays = 14 });

        var (status, second, _) = await replica.AsKarimAsync(HttpMethod.Get, Policy + "?page=2&size=1", null, Admins, (TestIdentity.SubjectHeader, "nadia"), (TestIdentity.EmailHeader, "nadia@acme.example"));

        Assert.Equal((HttpStatusCode.OK, 2), (status, decided.GetProperty("decisions").GetArrayLength()));
        Assert.False(decided.TryGetProperty("page", out _));
        Assert.Equal(14, second.GetProperty("policy").GetProperty("longestDays").GetInt32());
        Assert.Equal(7, Assert.Single(second.GetProperty("decisions").EnumerateArray()).GetProperty("policy").GetProperty("longestDays").GetInt32());
        Assert.Equal("""{"number":2,"size":1,"total":2}""", second.GetProperty("page").GetRawText());
    }

    // AC-01
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_shorter_duration_counts_for_the_next_token_alone(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        await first.CreateAsync("proposal");
        var before = await MineAsync(second);

        var (status, answer) = await DecideAsync(first, new { longestDays = 7 });
        var (refused, refusal, _) = await AskAsync(second, 30);
        var after = await MineAsync(second);
        var (created, _, _) = await AskAsync(second, 7);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""
            {"policy":{"open":true,"longestDays":7,"permissions":["reading","generation","proposal"]},"decisions":[{"person":"nadia","at":"2027-01-12T09:00:00+00:00","policy":{"open":true,"longestDays":7,"permissions":["reading","generation","proposal"]}}]}
            """, answer.GetRawText());
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TokenDurationRefused"), (refused, Proposals.Refusal(refusal)));
        Assert.Contains("7 jours au plus", Detail(refusal), StringComparison.Ordinal);
        Assert.Equal((Widest, 7), (before.GetProperty("policy").GetRawText(), after.GetProperty("policy").GetProperty("longestDays").GetInt32()));
        Assert.Equal(before.GetProperty("tokens").GetRawText(), after.GetProperty("tokens").GetRawText());
        Assert.Equal(HttpStatusCode.Created, created);
    }

    // AC-02: no pull request is opened with the token, on the replica that did not take the decision.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_permission_withdrawn_serves_no_more_to_a_token_already_created(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var token = await first.CreateAsync("proposal");
        var (allowed, _, _) = await second.WithAsync(token, HttpMethod.Post, "/api/proposals/unknown/pull-request");

        await DecideAsync(first, new { strongestPermission = "generation" });
        var (opening, refusal, _) = await second.WithAsync(token, HttpMethod.Post, "/api/proposals/unknown/pull-request");
        var (reading, _, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        var (asked, notAllowed, _) = await AskAsync(second, 7, "proposal");

        Assert.NotEqual(HttpStatusCode.Forbidden, allowed);
        Assert.Equal((HttpStatusCode.Forbidden, "TokenMayNotPropose"), (opening, Proposals.Refusal(refusal)));
        Assert.Equal(HttpStatusCode.OK, reading);
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TokenPermissionNotAllowed"), (asked, Proposals.Refusal(notAllowed)));
        Assert.Equal((0, 0), (first.Forge.Opened, second.Forge.Opened));
    }

    // AC-03
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Closed_tokens_are_refused_on_every_replica_until_they_are_opened_again(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var token = await first.CreateAsync("reading");

        await DecideAsync(first, new { open = false });
        var (closed, refusal, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        var (asked, notCreated, _) = await AskAsync(second, 7);
        var mine = await MineAsync(second);
        var id = mine.GetProperty("tokens")[0].GetProperty("id").GetString();
        await DecideAsync(second, new { open = true });
        var (opened, _, _) = await first.WithAsync(token, HttpMethod.Get, Catalogue);
        await DecideAsync(second, new { open = false });
        var (revoked, _, _) = await first.AsKarimAsync(HttpMethod.Delete, "/api/personal-tokens/" + id);

        const string Said = "Les jetons personnels sont désactivés par l'administrateur";
        Assert.Equal((HttpStatusCode.Forbidden, "PersonalTokensClosed", Said), (closed, Proposals.Refusal(refusal), Detail(refusal)));
        Assert.Equal((HttpStatusCode.Forbidden, "PersonalTokensClosed", Said), (asked, Proposals.Refusal(notCreated), Detail(notCreated)));
        Assert.Equal((false, 1), (mine.GetProperty("policy").GetProperty("open").GetBoolean(), mine.GetProperty("tokens").GetArrayLength()));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NoContent), (opened, revoked));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PATCH")]
    public async Task Only_an_administrator_signed_in_to_the_page_reads_or_decides(string method)
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("proposal");
        var body = method == "PATCH" ? new { open = false } : null;

        var (karim, notAdministrator, _) = await host.AsKarimAsync(new HttpMethod(method), Policy, body);
        var (agent, byAgent, _) = await host.AsKarimAsync(new HttpMethod(method), Policy, body, Admins, (TestIdentity.AgentSpaceHeader, "paiements"));
        var (bearer, byToken, _) = await host.WithAsync(token, new HttpMethod(method), Policy, body);
        var (_, kept, cache) = await host.AsAsync("nadia", HttpMethod.Get, Policy, Admins);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (karim, Proposals.Refusal(notAdministrator)));
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (agent, Proposals.Refusal(byAgent)));
        Assert.Equal((HttpStatusCode.Forbidden, "PersonalTokenNotAccepted"), (bearer, Proposals.Refusal(byToken)));
        Assert.Equal(($$"""{"policy":{{Widest}},"decisions":[],"page":{{ContractApiTest.FirstPage(0)}}}""", "no-store"), (kept.GetRawText(), cache));
    }

    [Fact]
    public async Task A_policy_nobody_can_read_refuses_every_token_and_stops_nothing_else()
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("reading");
        await DecideAsync(host, new { longestDays = 7 });
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "personal-token-policy.jsonl"), "{\"open\":\"perhaps\"}\n", TestContext.Current.CancellationToken);

        var (call, refusal, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);
        var (decision, _) = await DecideAsync(host, new { open = true });
        var (page, _, _) = await host.AsKarimAsync(HttpMethod.Get, Catalogue);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "PersonalTokensUnreadable"), (call, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK), (decision, page));
    }

    private static string Detail(JsonElement refusal) => refusal.GetProperty("detail").GetString()!;

    private static async Task<JsonElement> MineAsync(PersonalTokenHost host) => (await host.AsKarimAsync(HttpMethod.Get, Mine)).Body;

    private static Task<(HttpStatusCode Status, JsonElement Body, string? Cache)> AskAsync(PersonalTokenHost host, int days, string permission = "reading") =>
        host.AsKarimAsync(HttpMethod.Post, Mine, new { name = "poste de Karim", space = "checkout", permission, days }, headers: ("Accept-Language", "fr"));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> DecideAsync(PersonalTokenHost host, object change)
    {
        var (status, body, _) = await host.AsKarimAsync(HttpMethod.Patch, Policy, change, Admins, (TestIdentity.SubjectHeader, "nadia"), (TestIdentity.EmailHeader, "nadia@acme.example"));
        return (status, body);
    }

    private async Task<PersonalTokenHost> StartedAsync(string mode)
    {
        var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);
        replicas.Add(host);
        await host.GiveAsync(Domain.Access.SpaceRole.Contributor);
        await host.HoldCatalogueAsync();
        return host;
    }
}
