using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Foundry.Api.Traffic;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.IntegrationTest.Cli;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The bounds of the personal tokens through the HTTP API and the command line (A6.1, A6.2, NFR-A04), on two replicas that share their state,
/// in files and in SQLite: 90 days, 30 days without a sign-in, 600 calls in a minute of the clock on each replica.
/// </summary>
public sealed class PersonalTokenLimitsApiTest : IDisposable
{
    private const string Mine = PersonalTokenHost.Route;
    private const string OfTheInstance = "/api/admin/personal-tokens";
    private const string OfCheckout = "/api/admin/team-spaces/checkout/personal-tokens";
    private const string Catalogue = "/api/portal/catalogue?scope=mine";
    private const string Admins = "foundry-admins";
    private const string Invented = "foundry_pat_0000000000000000000000000000000000000000000000000000000000000000";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-token-limits-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly List<PersonalTokenHost> replicas = [];

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        replicas.ForEach(replica => replica.Dispose());
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData(90, HttpStatusCode.Created)]
    [InlineData(120, HttpStatusCode.UnprocessableEntity)]
    public async Task A_token_asked_for_more_than_90_days_is_not_created(int days, HttpStatusCode expected)
    {
        var host = await StartedAsync("file");

        var (status, answer, _) = await host.AsKarimAsync(HttpMethod.Post, Mine, new { name = "poste de Karim", space = "checkout", permission = "reading", days }, headers: ("Accept-Language", "fr"));
        var (_, list, _) = await host.AsKarimAsync(HttpMethod.Get, Mine);

        Assert.Equal((expected, expected == HttpStatusCode.Created ? 1 : 0), (status, Tokens(list).Count()));
        Assert.Equal(expected != HttpStatusCode.Created, answer.GetRawText().Contains("90 jours au plus", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_token_sleeps_30_days_after_the_last_sign_in_whatever_it_calls_and_wakes_on_every_replica(string mode)
    {
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var token = await CreatedFor90DaysAsync(first);

        clock.SetUtcNow(At("2027-01-20T09:00:00Z"));
        var (between, _, _) = await first.WithAsync(token, HttpMethod.Get, Catalogue);
        clock.SetUtcNow(At("2027-01-31T23:59:59Z"));
        var (last, _, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        clock.SetUtcNow(At("2027-02-01T00:00:00Z"));
        var (asleep, refusal, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        var (_, all, _) = await first.AsAsync("nadia", HttpMethod.Get, OfTheInstance, Admins);
        await first.AsKarimAsync(HttpMethod.Get, "/api/my-team-spaces");
        var (awake, _, _) = await second.WithAsync(token, HttpMethod.Get, Catalogue);
        var (_, mine, _) = await second.AsKarimAsync(HttpMethod.Get, Mine);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Unauthorized, HttpStatusCode.OK), (between, last, asleep, awake));
        Assert.Equal(("PersonalTokenAsleep", "Reconnectez-vous à Foundry pour réactiver ce jeton"), (Proposals.Refusal(refusal), Text(refusal, "detail")));
        Assert.True(Assert.Single(Tokens(all)).GetProperty("token").GetProperty("asleep").GetBoolean());
        Assert.False(Assert.Single(Tokens(mine)).GetProperty("asleep").GetBoolean());
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_token_created_for_longer_before_the_limit_ends_90_days_after_its_creation_in_every_list_and_at_a_call(string mode)
    {
        clock.SetUtcNow(At("2027-01-10T09:00:00Z"));
        var host = await StartedAsync(mode);
        var token = await CreatedFor90DaysAsync(host);
        await LengthenAsync(mode, "2027-04-10", "2027-07-29");

        var (_, mine, _) = await host.AsKarimAsync(HttpMethod.Get, Mine);
        var (_, space, _) = await host.AsAsync("nadia", HttpMethod.Get, OfCheckout, Admins);
        var (_, all, _) = await host.AsAsync("nadia", HttpMethod.Get, OfTheInstance, Admins);
        clock.SetUtcNow(At("2027-04-10T23:59:59Z"));
        await host.AsKarimAsync(HttpMethod.Get, "/api/my-team-spaces");
        var (last, _, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);
        clock.Advance(TimeSpan.FromSeconds(1));
        var (over, refusal, _) = await host.WithAsync(token, HttpMethod.Get, Catalogue);

        Assert.All([Tokens(mine).Single(), Tokens(space).Single().GetProperty("token"), Tokens(all).Single().GetProperty("token")],
            one => Assert.Equal("2027-04-10", Text(one, "expiresOn")));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Unauthorized, "PersonalTokenExpired"), (last, over, Proposals.Refusal(refusal)));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_601st_call_of_a_minute_waits_for_the_next_one_and_takes_nothing_from_another_token_nor_replica(string mode)
    {
        clock.SetUtcNow(At("2027-01-02T10:15:40Z"));
        var (first, second) = (await StartedAsync(mode), await StartedAsync(mode));
        var (busy, other) = (await CreatedFor90DaysAsync(first), await first.CreateAsync("reading", "autre"));
        for (var call = 0; call < 650; call++)
        {
            await StatusAsync(first, Invented);
        }

        await SpendAsync(first, busy);
        clock.SetUtcNow(At("2027-01-02T10:15:50Z"));

        Assert.Equal((HttpStatusCode.TooManyRequests, "10", "TooManyTokenCalls"), await StatusAsync(first, busy));
        Assert.Equal((HttpStatusCode.OK, null, null), await StatusAsync(first, other));
        Assert.Equal((HttpStatusCode.OK, null, null), await StatusAsync(second, busy));
        Assert.Equal((HttpStatusCode.Unauthorized, null, "PersonalTokenRefused"), await StatusAsync(first, Invented));
        clock.SetUtcNow(At("2027-01-02T10:16:00Z"));
        Assert.Equal((HttpStatusCode.OK, null, null), await StatusAsync(first, busy));
    }

    [Fact]
    public async Task Past_the_limit_the_storage_is_no_longer_read_and_calls_at_once_never_pass_it()
    {
        var host = await StartedAsync("file");
        var token = await CreatedFor90DaysAsync(host);

        var answers = await Task.WhenAll(Enumerable.Range(0, 640).Select(_ => StatusAsync(host, token)));
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "personal-tokens.jsonl"), "{ torn }\n", Stop);
        var (full, _, _) = await StatusAsync(host, token);
        clock.Advance(TimeSpan.FromMinutes(1));
        var (next, _, _) = await StatusAsync(host, token);

        Assert.Equal(600, answers.Count(answer => answer.Status == HttpStatusCode.OK));
        Assert.Equal(40, answers.Count(answer => answer.Status == HttpStatusCode.TooManyRequests));
        Assert.Equal((HttpStatusCode.TooManyRequests, HttpStatusCode.ServiceUnavailable), (full, next));
    }

    // 700 calls wait for the storage at once: only the 600 the minute has room for reached it, the others are answered without it.
    [Fact]
    public async Task Calls_made_at_once_read_the_storage_no_more_than_the_limit()
    {
        var (host, reads) = await StartedWithHeldReadsAsync();
        var token = await CreatedFor90DaysAsync(host);
        using var replica = Holding(host, reads);

        var calls = Enumerable.Range(0, 700).Select(_ => StatusAsync(replica, token)).ToList();
        await UntilAsync(() => reads.Asked + calls.Count(call => call.IsCompleted) >= 700);
        var asked = reads.Asked;
        reads.Release();
        var answers = await Task.WhenAll(calls);

        Assert.Equal(600, asked);
        Assert.Equal(600, answers.Count(answer => answer.Status == HttpStatusCode.OK));
    }

    // A script that leaves before the answer has cost its reading all the same.
    [Fact]
    public async Task Calls_left_while_the_storage_is_read_count()
    {
        var (host, reads) = await StartedWithHeldReadsAsync();
        var token = await CreatedFor90DaysAsync(host);
        using var replica = Holding(host, reads);
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Stop);

        var calls = Enumerable.Range(0, 600).Select(_ => StatusAsync(replica, token, leaving.Token)).ToList();
        await UntilAsync(() => reads.Asked >= 600);
        await leaving.CancelAsync();
        reads.Release();
        await Task.WhenAll(calls.Select(call => Record.ExceptionAsync(() => call).AsTask()));

        Assert.Equal(HttpStatusCode.TooManyRequests, (await StatusAsync(replica, token)).Status);
        Assert.Equal(600, reads.Asked);
    }

    [Fact]
    public async Task A_call_answered_429_by_the_busy_import_of_HAR_files_is_no_use_either()
    {
        var host = await StartedAsync("file");
        var token = await host.CreateAsync("generation");
        var imports = host.Services.GetRequiredService<HarImports>();
        while (imports.TryEnter())
        {
            // Every place is taken.
        }

        var (busy, _, _) = await host.WithAsync(token, HttpMethod.Post, "/api/traffic/har", new { });
        await host.DisposeAsync();
        var (_, list, _) = await (await StartedAsync("file")).AsKarimAsync(HttpMethod.Get, Mine);

        Assert.Equal(HttpStatusCode.TooManyRequests, busy);
        Assert.Equal(JsonValueKind.Null, Assert.Single(Tokens(list)).GetProperty("lastUsedAt").ValueKind);
    }

    // Neither a sleeping token nor one that calls too often has served: its last use stays that of the last call it opened.
    [Fact]
    public async Task A_call_refused_by_a_bound_is_no_use()
    {
        var host = await StartedAsync("file");
        var token = await CreatedFor90DaysAsync(host);
        await SpendAsync(host, token);
        await StatusAsync(host, token);
        clock.SetUtcNow(At("2027-02-01T09:00:00Z"));
        await StatusAsync(host, token);
        await host.DisposeAsync();

        var (_, list, _) = await (await StartedAsync("file")).AsKarimAsync(HttpMethod.Get, Mine);

        Assert.Equal(At("2027-01-01T09:00:00Z"), Assert.Single(Tokens(list)).GetProperty("lastUsedAt").GetDateTimeOffset());
    }

    [Theory]
    [InlineData("en", "Sign in to Foundry again to reactivate this token", "Too many calls, try again in a minute")]
    [InlineData("fr", "Reconnectez-vous à Foundry pour réactiver ce jeton", "Trop d'appels, réessayez dans une minute")]
    public async Task The_command_line_says_why_as_for_the_other_refusals(string language, string asleep, string tooMany)
    {
        var host = await StartedAsync("file", served: true);
        var token = await CreatedFor90DaysAsync(host);
        var variables = new Dictionary<string, string>
        {
            ["FOUNDRY_URL"] = host.ClientOptions.BaseAddress.ToString(),
            ["FOUNDRY_TOKEN"] = token,
            ["LANG"] = language + ".UTF-8",
        };
        await SpendAsync(host, token);

        var spent = await CliRun.In(variables, "apis", "--mine");
        var spentJson = await CliRun.In(variables, "apis", "--mine", "--json");
        clock.SetUtcNow(At("2027-02-01T09:00:00Z"));
        var late = await CliRun.In(variables, "apis", "--mine");
        var lateJson = await CliRun.In(variables, "apis", "--mine", "--json");
        var refused = await CliRun.In(new Dictionary<string, string>(variables) { ["FOUNDRY_TOKEN"] = Invented }, "apis", "--mine");

        Assert.Contains(tooMany, spent.Errors, StringComparison.Ordinal);
        Assert.Contains(asleep, late.Errors, StringComparison.Ordinal);
        Assert.NotEqual(0, refused.ExitCode);
        Assert.All([spent, spentJson, late, lateJson], run => Assert.Equal(refused.ExitCode, run.ExitCode));
        Assert.Contains("\"TooManyTokenCalls\"", spentJson.Described, StringComparison.Ordinal);
        Assert.Contains("\"PersonalTokenAsleep\"", lateJson.Described, StringComparison.Ordinal);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

    private static string Text(JsonElement body, string name) => body.GetProperty(name).GetString()!;

    private static IEnumerable<JsonElement> Tokens(JsonElement list) => list.GetProperty("tokens").EnumerateArray();

    private static async Task<string> CreatedFor90DaysAsync(PersonalTokenHost host)
    {
        var (status, created, _) = await host.AsKarimAsync(HttpMethod.Post, Mine, new { name = "poste de Karim", space = "checkout", permission = "reading", days = 90 });
        Assert.Equal(HttpStatusCode.Created, status);
        return Text(created, "token");
    }

    /// <summary>Makes the 600 calls of this minute, every one accepted.</summary>
    private static async Task SpendAsync(PersonalTokenHost host, string token)
    {
        for (var call = 0; call < 600; call++)
        {
            Assert.Equal(HttpStatusCode.OK, (await StatusAsync(host, token)).Status);
        }
    }

    private static async Task<(HttpStatusCode Status, string? RetryAfter, string? Reason)> StatusAsync(
        WebApplicationFactory<Program> host, string token, CancellationToken? leaving = null)
    {
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync(new Uri(Catalogue, UriKind.Relative), leaving ?? Stop);
        return (response.StatusCode, response.Headers.RetryAfter?.ToString(),
            response.IsSuccessStatusCode ? null : Proposals.Refusal(JsonDocument.Parse(await response.Content.ReadAsStringAsync(Stop)).RootElement));
    }

    private async Task<(PersonalTokenHost Host, HeldReads Reads)> StartedWithHeldReadsAsync() => (await StartedAsync("file"), new HeldReads());

    /// <summary>Another replica, whose reads of the tokens wait until they are released.</summary>
    private static WebApplicationFactory<Program> Holding(PersonalTokenHost host, HeldReads reads) => host.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        services.Replace(ServiceDescriptor.Singleton<IPersonalTokenRepository>(provider => reads.Over(provider.GetRequiredService<ReadablePersonalTokens>())))));

    private static async Task UntilAsync(Func<bool> reached)
    {
        using var late = CancellationTokenSource.CreateLinkedTokenSource(Stop);
        late.CancelAfter(TimeSpan.FromSeconds(60));
        while (!reached())
        {
            await Task.Delay(20, late.Token);
        }
    }

    /// <summary>Gives the token kept the last day an older Foundry wrote.</summary>
    private async Task LengthenAsync(string mode, string last, string former)
    {
        if (mode == "file")
        {
            var journal = Path.Combine(folder.FullName, "decisions", ".access", "personal-tokens.jsonl");
            var kept = await File.ReadAllTextAsync(journal, Stop);
            Assert.Contains(last, kept, StringComparison.Ordinal);
            await File.WriteAllTextAsync(journal, kept.Replace(last, former, StringComparison.Ordinal), Stop);
            return;
        }

        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path.Combine(folder.FullName, "foundry.db")};Pooling=False");
        await connection.OpenAsync(Stop);
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE personal_tokens SET line = replace(line, @last, @former) WHERE line LIKE '%' || @last || '%'";
        command.Parameters.AddWithValue("@last", last);
        command.Parameters.AddWithValue("@former", former);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(Stop));
    }

    private async Task<PersonalTokenHost> StartedAsync(string mode, bool served = false)
    {
        var host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);
        if (served)
        {
            host.UseKestrel(0);
            host.StartServer();
        }

        replicas.Add(host);
        await host.GiveAsync(SpaceRole.Contributor);
        await host.HoldCatalogueAsync();
        return host;
    }

    /// <summary>The tokens as the storage gives them, each search by fingerprint counted and held until the test releases them.</summary>
    private sealed class HeldReads : IPersonalTokenRepository
    {
        private readonly TaskCompletionSource released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private IPersonalTokenRepository tokens = null!;
        private int asked;

        public int Asked => Volatile.Read(ref asked);

        public HeldReads Over(IPersonalTokenRepository kept)
        {
            tokens = kept;
            return this;
        }

        public void Release() => released.TrySetResult();

        public async Task<PersonalToken?> FindAsync(TokenFingerprint fingerprint, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref asked);
            await released.Task.WaitAsync(cancellationToken);
            return await tokens.FindAsync(fingerprint, cancellationToken);
        }

        public Task AddAsync(PersonalToken token, CancellationToken cancellationToken) => tokens.AddAsync(token, cancellationToken);

        public Task<PersonalToken?> FindAsync(PersonalTokenId id, CancellationToken cancellationToken) => tokens.FindAsync(id, cancellationToken);

        public Task<IReadOnlyList<PersonalToken>> OfAsync(PersonId person, CancellationToken cancellationToken) => tokens.OfAsync(person, cancellationToken);

        public Task<IReadOnlyList<PersonalToken>> AllAsync(CancellationToken cancellationToken) => tokens.AllAsync(cancellationToken);

        public Task SaveAsync(PersonalToken revoked, CancellationToken cancellationToken) => tokens.SaveAsync(revoked, cancellationToken);
    }
}
