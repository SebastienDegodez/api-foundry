using System.Net;
using System.Text.Json;
using Foundry.Domain.Access;
using Foundry.IntegrationTest.Cli;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The revocation of the personal tokens and their last use through the HTTP API (A6.4), on two replicas that share their state, in files
/// and in SQLite: a token revoked on one is refused by the other at its next call, whoever may not revoke a token learns nothing of it, and
/// a storage that keeps no use stops no call.
/// </summary>
public sealed class PersonalTokenRevocationApiTest : IDisposable
{
    private const string Mine = PersonalTokenHost.Route;
    private const string OfCheckout = "/api/admin/team-spaces/checkout/personal-tokens";
    private const string OfTheInstance = "/api/admin/personal-tokens";
    private const string Catalogue = "/api/portal/catalogue?scope=mine";
    private const string Admins = "foundry-admins";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-token-revocation-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 14, 10, 15, 0, TimeSpan.Zero));
    private readonly List<PersonalTokenHost> replicas = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        replicas.ForEach(replica => replica.Dispose());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_token_revoked_on_one_replica_is_refused_by_the_other_at_its_next_call_and_the_revocation_is_told(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var token = await first.CreateAsync("reading");
        var (before, _, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        var id = await IdAsync(first);

        var (revoked, _, cache) = await first.AsAsync("nadia", HttpMethod.Delete, Token(id), Admins);
        var (after, refusal, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        clock.Advance(TimeSpan.FromMinutes(5));
        var (twice, _, _) = await second.AsKarimAsync(HttpMethod.Delete, Token(id));
        var (_, list, _) = await second.AsKarimAsync(HttpMethod.Get, Mine);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.NoContent, "no-store"), (before, revoked, cache));
        Assert.Equal((HttpStatusCode.Unauthorized, "PersonalTokenRevoked"), (after, Proposals.Refusal(refusal)));
        Assert.StartsWith("Jeton révoqué", Text(refusal, "detail"), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NoContent, twice);
        var told = Assert.Single(Tokens(list)).GetProperty("revoked");
        Assert.Equal(("nadia", new DateTimeOffset(2027, 1, 14, 10, 15, 0, TimeSpan.Zero)), (Text(told, "person"), told.GetProperty("at").GetDateTimeOffset()));
    }

    // #1207: what a person created is taken back at the address they created it at
    [Fact]
    public async Task A_person_takes_back_a_token_at_the_address_they_created_it_at()
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("reading");
        var id = await IdAsync(host);

        var (ofAnother, refusal, _) = await host.AsAsync("paul", HttpMethod.Delete, $"{Mine}/{id}");
        var (revoked, _, cache) = await host.AsKarimAsync(HttpMethod.Delete, $"{Mine}/{id}");
        var (twice, _, _) = await host.AsKarimAsync(HttpMethod.Delete, $"{Mine}/{id}");
        var (after, _, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);

        Assert.Equal((HttpStatusCode.NotFound, "PersonalTokenNotFound"), (ofAnother, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent, "no-store"), (revoked, twice, cache));
        Assert.Equal(HttpStatusCode.Unauthorized, after);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_administrator_of_a_space_reads_and_revokes_its_tokens_alone_and_the_others_are_as_unknown(string mode)
    {
        var host = await StartedAsync(mode);
        await host.GiveAsync(SpaceRole.Administrator, email: "paul@acme.example");
        await host.CreateAsync("reading");
        var payments = await host.CreateAsync("reading", "paie", "paiements");
        var (_, all, cache) = await host.AsAsync("nadia", HttpMethod.Get, OfTheInstance, Admins);
        var ids = Tokens(all).ToDictionary(one => Text(one.GetProperty("token"), "name"), one => Text(one.GetProperty("token"), "id"));

        var (read, list, listCache) = await host.AsAsync("paul", HttpMethod.Get, OfCheckout);
        var (elsewhere, _, _) = await host.AsAsync("paul", HttpMethod.Get, "/api/admin/team-spaces/paiements/personal-tokens");
        var (whole, _, _) = await host.AsAsync("paul", HttpMethod.Get, OfTheInstance);
        var refused = new List<(HttpStatusCode, string)>();
        foreach (var id in new[] { ids["paie"], Guid.NewGuid().ToString(), "poste" })
        {
            var (status, refusal, _) = await host.AsAsync("paul", HttpMethod.Delete, Token(id));
            refused.Add((status, refusal.GetRawText()));
        }

        var (revoked, _, _) = await host.AsAsync("paul", HttpMethod.Delete, Token(ids["poste de Karim"]));
        var (still, _, _) = await host.WithAsync(payments, HttpMethod.Get, Catalogue);

        Assert.Equal(("no-store", "no-store", HttpStatusCode.OK, 2), (cache, listCache, read, ids.Count));
        var one = Assert.Single(Tokens(list));
        Assert.Equal(("karim", "poste de Karim"), (Text(one, "person"), Text(one.GetProperty("token"), "name")));
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (elsewhere, whole));
        Assert.Equal(HttpStatusCode.NotFound, refused[0].Item1);
        Assert.Contains("PersonalTokenNotFound", refused[0].Item2, StringComparison.Ordinal);
        Assert.Single(refused.Distinct());
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (revoked, still));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_last_use_is_told_to_every_replica_and_a_refused_call_leaves_none(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var refused = await first.CreateAsync("reading", "refusé");
        var used = await first.CreateAsync("reading", "servi");

        var (forbidden, _, _) = await first.WithAsync(refused, HttpMethod.Post, "/api/proposals/p-1/approval");
        var (answered, _, _) = await first.WithAsync(used, HttpMethod.Get, Catalogue);
        var told = await UntilAsync(async () => (await UsesAsync(second)).GetValueOrDefault("servi"));
        clock.Advance(TimeSpan.FromMinutes(59));
        await second.WithAsync(used, HttpMethod.Get, Catalogue);
        await second.WithAsync(refused, HttpMethod.Get, Catalogue);
        await UntilAsync(async () => (await UsesAsync(first)).GetValueOrDefault("refusé"));

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (forbidden, answered));
        Assert.Equal(new DateTimeOffset(2027, 1, 14, 10, 15, 0, TimeSpan.Zero), told);
        var uses = await UsesAsync(first);
        Assert.Equal((told, clock.GetUtcNow()), (uses["servi"], uses["refusé"]!.Value));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_use_noted_is_written_before_the_instance_stops(string mode)
    {
        // Served by Kestrel, which ends the calls before it stops: the in-memory server lets a call note its use too late.
        var (first, second) = (await StartedAsync(mode, served: true), await StartedAsync(mode));
        var token = await first.CreateAsync("reading");

        await first.WithAsync(token, HttpMethod.Get, Catalogue);
        await first.DisposeAsync();

        Assert.Equal(clock.GetUtcNow(), (await UsesAsync(second))["poste de Karim"]);
    }

    [Fact]
    public async Task A_use_that_cannot_be_written_stops_no_call_and_is_said_once()
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("reading");
        await File.WriteAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "personal-token-uses"), "a file where the folder goes", Stop);

        var (once, _, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);
        var (again, _, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);
        await UntilAsync(() => Task.FromResult(Unkept(host).FirstOrDefault()));
        var (listed, list, _) = await host.AsKarimAsync(HttpMethod.Get, Mine);
        await host.DisposeAsync();

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK), (once, again, listed));
        var one = Assert.Single(Tokens(list));
        Assert.Equal((JsonValueKind.Null, true), (one.GetProperty("lastUsedAt").ValueKind, one.GetProperty("lastUseUnknown").GetBoolean()));
        Assert.Single(Unkept(host));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_damaged_use_of_someone_else_closes_no_list_and_that_token_is_still_revoked(string mode)
    {
        var host = await StartedAsync(mode);
        var used = await host.CreateAsync("reading", "servi");
        await host.WithAsync(used, HttpMethod.Get, Catalogue);
        await UntilAsync(async () => (await UsesAsync(host)).GetValueOrDefault("servi"));
        await DamageUsesAsync(mode);

        var (mine, list, _) = await host.AsKarimAsync(HttpMethod.Get, Mine);
        var (space, ofTheSpace, _) = await host.AsAsync("nadia", HttpMethod.Get, OfCheckout, Admins);
        var (instance, all, _) = await host.AsAsync("nadia", HttpMethod.Get, OfTheInstance, Admins);
        var (revoked, _, _) = await host.AsAsync("nadia", HttpMethod.Delete, Token(await IdAsync(host)), Admins);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.NoContent), (mine, space, instance, revoked));
        JsonElement[] told = [Tokens(list).Single(), Tokens(ofTheSpace).Single().GetProperty("token"), Tokens(all).Single().GetProperty("token")];
        Assert.All(told, one => Assert.Equal((JsonValueKind.Null, true), (one.GetProperty("lastUsedAt").ValueKind, one.GetProperty("lastUseUnknown").GetBoolean())));
    }

    // Nadia authorised an agent for checkout: it carries her groups, and reads no more of the tokens than it revokes.
    [Fact]
    public async Task An_agent_neither_reads_nor_revokes_the_tokens_even_with_the_groups_of_an_administrator()
    {
        var host = await StartedAsync("file");
        await host.CreateAsync("reading");
        var id = await IdAsync(host);

        foreach (var (method, route, reason) in new[]
        {
            (HttpMethod.Get, OfCheckout, "MembersManagementMissing"), (HttpMethod.Get, OfTheInstance, "NotAnAdministrator"),
            (HttpMethod.Delete, Token(id), "WebSignInRequired"), (HttpMethod.Get, Mine, "WebSignInRequired"),
        })
        {
            var (status, refusal, _) = await host.AsKarimAsync(method, route, null, Admins, (TestIdentity.SubjectHeader, "nadia"), (TestIdentity.AgentSpaceHeader, "checkout"));
            Assert.Equal((HttpStatusCode.Forbidden, reason), (status, Proposals.Refusal(refusal)));
        }
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Tokens_nobody_can_read_open_nothing_and_are_listed_to_nobody(string mode)
    {
        var host = await StartedAsync(mode);
        var token = await host.CreateAsync("reading");
        await DamageAsync(mode);

        var (call, refusal, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);
        var (space, _, _) = await host.AsAsync("nadia", HttpMethod.Get, OfCheckout, Admins);
        var (instance, told, _) = await host.AsAsync("nadia", HttpMethod.Get, OfTheInstance, Admins);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "PersonalTokensUnreadable"), (call, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable), (space, instance));
        Assert.Equal("PersonalTokensUnreadable", Proposals.Refusal(told));
    }

    [Fact]
    public async Task The_person_who_lost_every_role_still_reads_and_revokes_their_own()
    {
        var host = await StartedAsync("file");
        await host.CreateAsync("reading");
        await host.GiveAsync(null);

        var id = await IdAsync(host);
        var (revoked, _, _) = await host.AsKarimAsync(HttpMethod.Delete, Token(id), groups: "none");
        var (_, list, _) = await host.AsKarimAsync(HttpMethod.Get, Mine, groups: "none");

        Assert.Equal(HttpStatusCode.NoContent, revoked);
        Assert.Equal("karim", Text(Assert.Single(Tokens(list)).GetProperty("revoked"), "person"));
    }

    [Theory]
    [InlineData("en", "Token revoked")]
    [InlineData("fr", "Jeton révoqué")]
    public async Task The_command_line_says_that_its_token_was_revoked(string language, string revoked)
    {
        var host = await StartedAsync("file", served: true);
        var variables = new Dictionary<string, string>
        {
            ["FOUNDRY_URL"] = host.ClientOptions.BaseAddress.ToString(),
            ["FOUNDRY_TOKEN"] = await host.CreateAsync("reading"),
            ["LANG"] = language + ".UTF-8",
        };
        await host.AsKarimAsync(HttpMethod.Delete, Token(await IdAsync(host)));

        var run = await CliRun.In(variables, "apis", "--mine");

        Assert.NotEqual(0, run.ExitCode);
        Assert.Contains(revoked, run.Errors, StringComparison.Ordinal);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static string Token(string id) => $"/api/personal-tokens/{id}";

    private static string Text(JsonElement body, string name) => body.GetProperty(name).GetString()!;

    private static IEnumerable<JsonElement> Tokens(JsonElement list) => list.GetProperty("tokens").EnumerateArray();

    private static IEnumerable<string> Unkept(PersonalTokenHost host) => host.Logged.Where(line => line.Contains("The last use of a personal token could not be kept", StringComparison.Ordinal));

    /// <summary>The identifier of the one token of Karim.</summary>
    private static async Task<string> IdAsync(PersonalTokenHost host) => Text(Assert.Single(Tokens((await host.AsKarimAsync(HttpMethod.Get, Mine)).Body)), "id");

    /// <summary>The last use of each token of Karim, by its name.</summary>
    private static async Task<Dictionary<string, DateTimeOffset?>> UsesAsync(PersonalTokenHost host) =>
        Tokens((await host.AsKarimAsync(HttpMethod.Get, Mine)).Body).ToDictionary(
            one => Text(one, "name"), one => one.GetProperty("lastUsedAt") is { ValueKind: JsonValueKind.String } last ? last.GetDateTimeOffset() : (DateTimeOffset?)null);

    /// <summary>What is written after the answer of a call, awaited ten seconds at most.</summary>
    private static async Task<T> UntilAsync<T>(Func<Task<T?>> read)
    {
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if (await read() is { } found)
            {
                return found;
            }

            await Task.Delay(50, Stop);
        }

        throw new TimeoutException("nothing was written after the call");
    }

    private async Task DamageAsync(string mode)
    {
        if (mode == "file")
        {
            await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "personal-tokens.jsonl"), "{ torn }\n", Stop);
            return;
        }

        await SqlAsync("UPDATE personal_tokens SET line = '{ torn }'");
    }

    private async Task DamageUsesAsync(string mode)
    {
        if (mode == "file")
        {
            await File.WriteAllTextAsync(Directory.GetFiles(Path.Combine(folder.FullName, "decisions", ".access", "personal-token-uses")).Single(), "hier", Stop);
            return;
        }

        await SqlAsync("UPDATE personal_tokens SET used_at = 'hier'");
    }

    private async Task SqlAsync(string text)
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path.Combine(folder.FullName, "foundry.db")};Pooling=False");
        await connection.OpenAsync(Stop);
        await using var command = connection.CreateCommand();
        command.CommandText = text;
        await command.ExecuteNonQueryAsync(Stop);
    }

    private async Task<PersonalTokenHost> StartedAsync(string mode, bool served = false)
    {
        var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);
        if (served)
        {
            host.UseKestrel();
            host.StartServer();
        }

        replicas.Add(host);
        await host.GiveAsync(SpaceRole.Contributor);
        await host.HoldCatalogueAsync();
        return host;
    }
}
