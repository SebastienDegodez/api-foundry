using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contract an SDK repository of Azure DevOps is generated from (EP-007), read by its pipeline with the token its organisation signs, through the HTTP API:
/// taken when its organisation is declared at the moment of the call, its signature good, its audience the fixed one, its signature recent, its repository the
/// one given and its branch the default one; every other one refused with the same answer, whatever was wrong with it. The issuers are simulated by a real
/// Microcks in a container (<see cref="PipelinesIssuerSimulation"/>, PRD §11 Tests).
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed partial class AzureDevOpsPipelineTokenTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IAsyncLifetime
{
    private const string Commit = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Trusted = "/api/admin/trusted-forges";
    private const string Pipelines = "/api/portal/apis/acme-payments/trusted-pipelines";
    private const string SdkTab = "/api/portal/apis/acme-payments/sdk-repositories";
    private const string Payments = "acme-payments";
    private const string Unknown = "acme-unknown";
    private const string Undeclared = PipelinesIssuerSimulation.Fabrikam;

    /// <summary>A byte order mark, line endings of Windows, a byte that is no UTF-8.</summary>
    private static readonly byte[] Bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("openapi: 3.0.3\r\ninfo: # été\r\n"), 0xE9, 0x0A];

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-azure-tokens-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private AzureDevOpsServer forge = null!;
    private AzureDevOpsSdkHost host = null!;

    public async ValueTask InitializeAsync()
    {
        forge = await AzureDevOpsServer.StartAsync(PipelinesIssuerSimulation.AddressOf(infrastructure), TestContext.Current.CancellationToken);
        forge.HoldTheRegeneration();
        host = await Host("file").SeededAsync();
        await host.ImportedAsync("2.4.0", Commit, Bytes);
    }

    public async ValueTask DisposeAsync()
    {
        await host.DisposeAsync();
        await forge.DisposeAsync();
        folder.Delete(recursive: true);
    }

    // AC-01, AC-02
    [Fact]
    public async Task The_pipeline_of_the_repository_given_reads_the_contract_and_its_file_byte_for_byte()
    {
        var (status, body) = await host.WithAsync(TokenOf());
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, FileRoute);
        request.Headers.Authorization = new("Bearer", TokenOf());
        using var file = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(("2.4.0", AzureDevOpsServer.ContractRepository, Commit), (Text(body, "version"), Text(body, "repository"), Text(body, "commit")));
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal(Bytes, await file.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
    }

    public static TheoryData<string, string?> OtherTokens => new()
    {
        // AC-04: another repository of the same organisation, whatever its subject says; then a repository nobody can tell.
        { "rpo_id", $"\"{AzureDevOpsServer.OtherId}\"" },
        { "rpo_id", null },
        { "rpo_id", "\"\"" },
        { "rpo_id", "812734" },
        { "rpo_id", $"[\"{AzureDevOpsServer.SdkId}\"]" },
        { "rpo_id", $"[\"{AzureDevOpsServer.OtherId}\",\"{AzureDevOpsServer.SdkId}\"]" },
        { "rpo_id", $$"""{"id":"{{AzureDevOpsServer.SdkId}}"}""" },
        { "rpo_id", "\"acme-payments-sdk-dotnet\"" },
        // Another branch, a pull request, a tag, no branch.
        { "rpo_ref", "\"refs/heads/feature\"" },
        { "rpo_ref", "\"refs/heads/main2\"" },
        { "rpo_ref", "\"refs/pull/7/merge\"" },
        { "rpo_ref", "\"refs/tags/main\"" },
        { "rpo_ref", "\"main\"" },
        { "rpo_ref", "\"\"" },
        { "rpo_ref", null },
        { "rpo_ref", "1" },
        { "rpo_ref", "[\"refs/heads/main\"]" },
        // Another pipeline of the same repository, one made of steps typed on the page for instance, or none that can be told.
        { "def_id", "\"2\"" },
        { "def_id", "\"01\"" },
        { "def_id", "\"\"" },
        { "def_id", "[\"1\"]" },
        { "def_id", null },
        // Signed for a service connection, or for nobody.
        { "sub", "\"sc://contoso/Payments/azure\"" },
        { "sub", "\"\"" },
        { "sub", null },
        // Another audience, none, or the good one among others.
        { "aud", "\"https://foundry.acme.example\"" },
        { "aud", "\"api://azureadtokenexchange\"" },
        { "aud", "[\"api://AzureADTokenExchange\",\"https://other.example\"]" },
        { "aud", "[]" },
        { "aud", null },
        // Out of its time, or that does not tell it.
        { "exp", "1700000000" },
        { "exp", null },
        { "nbf", "4000000000" },
        { "iat", "1700000000" },
        { "iat", "4000000000" },
        { "iat", null },
    };

    [Theory]
    [MemberData(nameof(OtherTokens))]
    public async Task Any_other_token_is_refused_with_the_same_answer(string claim, string? value)
    {
        var bearer = TokenOf(new Dictionary<string, object?> { [claim] = value is null ? null : JsonNode.Parse(value) });

        await RefusedAsync(host, bearer);
        await RefusedAsync(host, bearer, FileRoute);
    }

    // What cannot be read as a token at all is none, as for every other caller.
    [Fact]
    public async Task A_time_of_signature_that_is_no_number_is_no_token() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.WithAsync(TokenOf(new Dictionary<string, object?> { ["iat"] = "now" }))).Status);

    // An audience in a list of one is the same audience.
    [Fact]
    public async Task The_fixed_audience_alone_in_a_list_is_taken() =>
        Assert.Equal(HttpStatusCode.OK, (await host.WithAsync(TokenOf(new Dictionary<string, object?> { ["aud"] = new JsonArray("api://AzureADTokenExchange") }))).Status);

    // Microsoft documents no claim: the identifier of a pipeline is a number elsewhere in its API.
    [Fact]
    public async Task The_pipeline_named_by_a_number_is_the_same() =>
        Assert.Equal(HttpStatusCode.OK, (await host.WithAsync(TokenOf(new Dictionary<string, object?> { ["def_id"] = 1 }))).Status);

    // An import of a collection may copy the identifiers of its repositories to another organisation: the one that signed must be the one that holds the repository.
    [Fact]
    public async Task Another_organisation_declared_opens_nothing_of_this_repository()
    {
        var copy = PipelinesIssuerSimulation.TokenOf(forge.Issuers + "/" + Undeclared, AzureDevOpsServer.SdkId, clock.GetUtcNow());
        var (declared, _) = await host.AsAsync("thomas", HttpMethod.Post, Trusted, new { name = "contoso-dryrun", organisation = Undeclared });

        Assert.Equal(HttpStatusCode.OK, declared);
        await RefusedAsync(host, copy);
        await RefusedAsync(host, copy, FileRoute);
        Assert.Equal(HttpStatusCode.OK, (await host.WithAsync(TokenOf())).Status);
        // AC-05: contoso withdrawn, its copy does not stand for it.
        await host.AsAsync("thomas", HttpMethod.Delete, Trusted + "/" + PipelinesIssuerSimulation.Contoso);
        await RefusedAsync(host, copy);
    }

    // What Foundry may not learn of the organisation or of the pipeline is never taken for granted.
    [Theory]
    [InlineData("GET connectionData")]
    [InlineData("GET definitions")]
    public async Task An_organisation_or_a_pipeline_Foundry_may_not_read_opens_nothing(string call)
    {
        forge.Refused[call] = 403;

        await RefusedAsync(host, TokenOf());
    }

    // The pipeline reads one answer whatever is wrong; whoever runs Foundry reads which, on one line.
    [Theory]
    [InlineData("rpo_id", AzureDevOpsServer.OtherId, AzureDevOpsServer.OtherId, AzureDevOpsServer.SdkId)]
    [InlineData("rpo_ref", "main", "on main", "on refs/heads/main")]
    [InlineData("rpo_ref", "refs/heads/x\r\nforged", @"on refs/heads/x\u000d\u000aforged", "on refs/heads/main")]
    [InlineData("def_id", "2", "pipeline 2", "pipeline 1")]
    public async Task The_log_tells_what_the_token_named_and_what_was_expected(string claim, string value, string named, string expected)
    {
        await RefusedAsync(host, TokenOf(new Dictionary<string, object?> { [claim] = value }));

        var line = Assert.Single(host.Logged, told => told.Contains("was refused the contract of acme-payments", StringComparison.Ordinal));
        Assert.Contains(named, line, StringComparison.Ordinal);
        Assert.Contains(expected, line, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', line);
    }

    [Fact]
    public async Task The_log_tells_what_the_scheme_refuses_too()
    {
        await RefusedAsync(host, TokenOf(new Dictionary<string, object?> { ["iss"] = forge.Issuers + "/" + Undeclared }));
        await RefusedAsync(host, TokenOf(new Dictionary<string, object?> { ["rpo_id"] = null }));

        Assert.Contains(host.Logged, line => line.Contains("not declared in Foundry", StringComparison.Ordinal) && line.Contains(Undeclared, StringComparison.Ordinal));
        Assert.Contains(host.Logged, line => line.Contains("rpo_id", StringComparison.Ordinal));
    }

    // Whatever end the token names: one intercepted, or asked for another service, is of no use a few minutes later.
    [Fact]
    public async Task A_token_is_taken_for_a_few_minutes_after_its_signature_only()
    {
        var bearer = TokenOf();
        clock.Advance(TimeSpan.FromMinutes(10));
        var (within, _) = await host.WithAsync(bearer);
        clock.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(HttpStatusCode.OK, within);
        await RefusedAsync(host, bearer);
    }

    [Fact]
    public async Task A_token_its_organisation_did_not_sign_is_refused_with_the_same_answer()
    {
        using var other = RSA.Create(2048);
        var signed = TokenOf();

        await RefusedAsync(host, TokenOf(credentials: PipelinesIssuerSimulation.Forged(other)));
        await RefusedAsync(host, TokenOf(credentials: PipelinesIssuerSimulation.PublicKeyAsSecret()));
        await RefusedAsync(host, Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""") + "." + signed.Split('.')[1] + ".");
        await RefusedAsync(host, signed[..^8] + "AAAAAAAA");
    }

    // The issuer an organisation declared nowhere has signs well: it is told nothing else, and Foundry does not ask it anything.
    [Theory]
    [InlineData(Undeclared)]
    [InlineData(PipelinesIssuerSimulation.Contoso + "/")]
    [InlineData(PipelinesIssuerSimulation.Contoso + "/../" + Undeclared)]
    [InlineData("")]
    public async Task A_token_of_an_organisation_nobody_declared_is_refused_and_its_issuer_is_never_asked(string organisation)
    {
        var before = await AskedAsync();

        await RefusedAsync(host, TokenOf(new Dictionary<string, object?> { ["iss"] = forge.Issuers + "/" + organisation }));

        Assert.Equal(before, await AskedAsync());
    }

    // Whatever does not begin with the address Foundry is set to is of no forge.
    [Fact]
    public async Task An_issuer_of_another_address_is_no_token_at_all() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await host.WithAsync(TokenOf(new Dictionary<string, object?> { ["iss"] = "https://vstoken.example/" + PipelinesIssuerSimulation.Contoso }))).Status);

    // AC-05: at the next call, on every replica, though the token is still good and the keys known.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_organisation_withdrawn_is_refused_at_the_next_call_on_every_replica(string mode)
    {
        var storage = PersonalTokenHost.StorageIn(Path.Combine(folder.CreateSubdirectory(mode).FullName), mode);
        await using var first = await new AzureDevOpsSdkHost(forge, storage, clock).SeededAsync();
        await using var second = new AzureDevOpsSdkHost(forge, storage, clock);
        await first.ImportedAsync("2.4.0", Commit, Bytes);
        var bearer = TokenOf();
        var before = ((await first.WithAsync(bearer)).Status, (await second.WithAsync(bearer)).Status);

        var (withdrawn, _) = await first.AsAsync("thomas", HttpMethod.Delete, Trusted + "/" + PipelinesIssuerSimulation.Contoso);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), before);
        Assert.Equal(HttpStatusCode.OK, withdrawn);
        await RefusedAsync(first, bearer);
        await RefusedAsync(second, bearer);
        await first.AsAsync("thomas", HttpMethod.Post, Trusted, new { name = "contoso", organisation = PipelinesIssuerSimulation.Contoso });
        Assert.Equal(HttpStatusCode.OK, (await second.WithAsync(bearer)).Status);
    }

    [Fact]
    public async Task While_the_issuer_does_not_answer_the_pipeline_is_asked_to_come_back_and_never_accepted()
    {
        await using var asked = await HostOfAsync(PipelinesIssuerSimulation.ComingBack());

        var (status, refusal) = await asked.WithAsync(TokenOf());
        clock.Advance(TimeSpan.FromSeconds(11));

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "IdentityProviderUnavailable"), (status, Reason(refusal)));
        Assert.Equal(HttpStatusCode.OK, (await asked.WithAsync(TokenOf())).Status);
    }

    [Fact]
    public async Task While_the_trusted_forges_cannot_be_read_nobody_is_accepted()
    {
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "trusted-forges.jsonl"), "{\"step\":\"suspended\"}\n", TestContext.Current.CancellationToken);

        var (status, refusal) = await host.WithAsync(TokenOf());

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TrustedForgesUnreadable"), (status, Reason(refusal)));
    }

    [Fact]
    public async Task A_key_the_organisation_changed_is_read_again_and_the_former_one_no_longer_accepted()
    {
        await using var asked = await HostOfAsync(PipelinesIssuerSimulation.ChangingItsKey());
        var former = TokenOf();
        Assert.Equal(HttpStatusCode.OK, (await asked.WithAsync(former)).Status);

        clock.Advance(TimeSpan.FromSeconds(61));

        Assert.Equal(HttpStatusCode.OK, (await asked.WithAsync(TokenOf(credentials: PipelinesIssuerSimulation.SignedBy(2)))).Status);
        await RefusedAsync(asked, former);
    }

    // The identifier decides, and the one Foundry learnt at the first contract is the only one: neither the new repository nor the former one.
    [Fact]
    public async Task A_repository_created_again_under_the_same_name_is_refused()
    {
        forge.Ids[AzureDevOpsServer.SdkRepository] = AzureDevOpsServer.OtherId;

        await RefusedAsync(host, TokenOf());
        await RefusedAsync(host, TokenOf(new Dictionary<string, object?> { ["rpo_id"] = AzureDevOpsServer.OtherId }));
    }

    [Fact]
    public async Task An_API_no_team_owns_any_more_opens_nothing()
    {
        await host.OwnedAsync(ApiOwner.Common());

        await RefusedAsync(host, TokenOf());
        await RefusedAsync(host, TokenOf(), FileRoute);
    }

    [Fact]
    public async Task An_Azure_DevOps_that_does_not_answer_is_a_temporary_failure()
    {
        forge.Answers = 503;

        var (status, refusal) = await host.WithAsync(TokenOf());

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "SdkRepositoryForgeUnavailable"), (status, Reason(refusal)));
    }

    // The revocation of a pipeline (#873) stands here too; only an administrator who gives the repository again trusts it again.
    [Fact]
    public async Task The_pipeline_of_the_SDK_repository_is_revoked_until_the_repository_is_given_again()
    {
        var (_, listed) = await host.AsAsync("thomas", HttpMethod.Get, Pipelines);
        var (revoked, left) = await host.AsAsync("thomas", HttpMethod.Delete, Pipelines + "/" + AzureDevOpsServer.SdkRepository);
        await RefusedAsync(host, TokenOf());
        var (authorised, reason) = await host.AsAsync("thomas", HttpMethod.Post, Pipelines, new { repository = AzureDevOpsServer.SdkRepository });
        await RefusedAsync(host, TokenOf());
        var (unknown, notAuthorised) = await host.AsAsync("thomas", HttpMethod.Delete, Pipelines + "/" + AzureDevOpsServer.OtherRepository);

        Assert.Equal(("Azure DevOps", AzureDevOpsServer.SdkRepository, true),
            (listed.GetProperty("pipelines")[0].GetProperty("forge").GetString(), listed.GetProperty("pipelines")[0].GetProperty("repository").GetString(), listed.GetProperty("pipelines")[0].GetProperty("sdk").GetBoolean()));
        Assert.Equal((HttpStatusCode.OK, 0), (revoked, left.GetProperty("pipelines").GetArrayLength()));
        Assert.Equal((HttpStatusCode.BadRequest, "RepositoryLocationInvalid"), (authorised, Proposals.Refusal(reason)));
        Assert.Equal((HttpStatusCode.NotFound, "PipelineNotAuthorised"), (unknown, Proposals.Refusal(notAuthorised)));
    }

    // A2.9, as on GitHub: the answer of an API that does not exist, on every replica, without Azure DevOps asked, until it is restored.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_pipeline_of_a_deleted_API_reads_what_that_of_an_unknown_one_does_until_it_is_restored(string mode)
    {
        var storage = PersonalTokenHost.StorageIn(folder.CreateSubdirectory("deleted-" + mode).FullName, mode);
        await using var first = await new AzureDevOpsSdkHost(forge, storage, clock).SeededAsync();
        await using var second = new AzureDevOpsSdkHost(forge, storage, clock);
        await first.ImportedAsync("2.4.0", Commit, Bytes);
        string[] routes = [AzureDevOpsSdkHost.Contract, FileRoute];
        async Task<IReadOnlyList<(HttpStatusCode, string)>> ReadAsync(string api) =>
            [.. await Task.WhenAll(routes.Select(async route => await second.WithAsync(TokenOf(), RouteOf(route, api)) is var (status, body) ? (status, body.Replace(Unknown, Payments, StringComparison.Ordinal)) : default))];
        var before = await ReadAsync(Payments);

        await DecideAsync(first, HttpMethod.Post);
        var asked = forge.Calls.Count;
        var deleted = await ReadAsync(Payments);
        // Azure DevOps silent tells the two apart no more.
        forge.Answers = 503;
        var silent = await ReadAsync(Payments);
        var unknown = await ReadAsync(Unknown);
        var never = forge.Calls.Count;
        forge.Answers = null;
        await RefusedAsync(second, TokenOf());
        await DecideAsync(first, HttpMethod.Delete);

        Assert.All(before, answer => Assert.Equal(HttpStatusCode.OK, answer.Item1));
        Assert.All(unknown, answer => Assert.Equal(HttpStatusCode.Forbidden, answer.Item1));
        Assert.Equal(unknown, deleted);
        Assert.Equal(unknown, silent);
        Assert.Equal(asked, never);
        Assert.Equal(before, await ReadAsync(Payments));
    }

    // The SDK repository and its pipeline, for the team and the administrator: neither shown, read, revoked nor initialised.
    [Fact]
    public async Task The_SDK_repository_of_a_deleted_API_is_named_nowhere_and_comes_back_with_it()
    {
        string[] lists = ["/api/admin/trusted-pipelines", "/api/admin/sdk-repositories", Pipelines, SdkTab];
        async Task<IReadOnlyList<string>> ListedAsync() => [.. await Task.WhenAll(lists.Select(async list => (await host.AsAsync("thomas", HttpMethod.Get, list)).Body.GetRawText()))];
        var before = await ListedAsync();

        await DecideAsync(host, HttpMethod.Post);
        var asked = forge.Calls.Count;
        var listed = await ListedAsync();
        foreach (var person in new[] { "ines", "thomas" })
        {
            foreach (var (method, route) in new[]
            {
                (HttpMethod.Get, Pipelines), (HttpMethod.Get, SdkTab), (HttpMethod.Get, AzureDevOpsSdkHost.Contract), (HttpMethod.Post, SdkTab + "/csharp/initialisation"),
                (HttpMethod.Delete, Pipelines + "/" + AzureDevOpsServer.SdkRepository),
            })
            {
                var (status, body) = await host.AsAsync(person, method, route);
                var (expected, unknown) = await host.AsAsync(person, method, RouteOf(route, Unknown));
                Assert.Equal((method, route, expected, unknown.GetRawText().Replace(Unknown, Payments, StringComparison.Ordinal)), (method, route, status, body.GetRawText()));
            }
        }

        var never = forge.Calls.Count;
        await DecideAsync(host, HttpMethod.Delete);

        Assert.All(before, list => Assert.Contains(AzureDevOpsServer.SdkRepository, list, StringComparison.Ordinal));
        Assert.All(listed, list => Assert.DoesNotContain(AzureDevOpsServer.SdkRepository, list, StringComparison.Ordinal));
        Assert.Equal(asked, never);
        Assert.Equal(before, await ListedAsync());
        Assert.Equal(HttpStatusCode.OK, (await host.WithAsync(TokenOf())).Status);
    }

    [Fact]
    public async Task While_nobody_can_tell_what_is_deleted_the_pipeline_reads_nothing()
    {
        await DecideAsync(host, HttpMethod.Post);
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".catalogue", "api-deletions.jsonl"), "{ torn\n", TestContext.Current.CancellationToken);

        var (status, refusal) = await host.WithAsync(TokenOf());

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "DeletedApisUnreadable"), (status, Reason(refusal)));
    }

    // This identity opens the contract of its SDK and nothing else: not even the contract a pipeline trusted by itself reads.
    [Fact]
    public async Task The_token_of_the_pipeline_opens_no_other_route()
    {
        var endpoints = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.TrimStart('/').StartsWith("api", StringComparison.Ordinal) && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Select(method => (Method: method, Route: "/" + endpoint.RoutePattern.RawText!.TrimStart('/'))))
            .ToList();
        var opened = new List<(string, HttpStatusCode)>();
        foreach (var (method, route) in endpoints)
        {
            var (status, _) = await host.WithAsync(TokenOf(), Parameter().Replace(route, "acme-payments"), new HttpMethod(method));
            if (status != HttpStatusCode.Unauthorized)
            {
                opened.Add((method + " " + route, status));
            }
        }

        Assert.True(endpoints.Count > 100, "only " + endpoints.Count + " routes");
        Assert.Equal(["GET /api/portal/apis/{name}/pipeline-contract", "GET /api/portal/apis/{name}/sdk-repositories/{language}/contract", "GET /api/portal/apis/{name}/sdk-repositories/{language}/contract/{commit}"],
            opened.Select(route => route.Item1).Order(StringComparer.Ordinal));
        Assert.Equal((HttpStatusCode.Forbidden, "PipelineNotTrusted"), await StatusAndReasonAsync("/api/portal/apis/acme-payments/pipeline-contract"));
        Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), await StatusAndReasonAsync("/api/portal/apis/acme-ledger/sdk-repositories/csharp/contract"));
    }

    /// <summary>The same address for this API; the repositories it names keep their names.</summary>
    private static string RouteOf(string route, string api) => route.Replace("/apis/" + Payments + "/", "/apis/" + api + "/", StringComparison.Ordinal);

    /// <summary>Thomas deletes acme-payments from the catalogue (POST), or restores it (DELETE).</summary>
    private static async Task DecideAsync(AzureDevOpsSdkHost asked, HttpMethod method)
    {
        var (status, _) = await asked.AsAsync("thomas", method, method == HttpMethod.Post ? DeletionsReplica.Route : $"{DeletionsReplica.Route}?api={Payments}", new { api = Payments });
        Assert.Equal(HttpStatusCode.OK, status);
    }

    private static string FileRoute => $"{AzureDevOpsSdkHost.Contract}/{Commit}?repository={Uri.EscapeDataString(AzureDevOpsServer.ContractRepository)}";

    private string TokenOf(IReadOnlyDictionary<string, object?>? claims = null, SigningCredentials? credentials = null) =>
        PipelinesIssuerSimulation.TokenOf(forge.Issuer, AzureDevOpsServer.SdkId, clock.GetUtcNow(), claims, credentials);

    /// <summary>How many times an issuer was asked anything, by any test of the run: only a difference means something.</summary>
    private Task<long> AskedAsync() => PipelinesIssuerSimulation.Simulation.SettledCallsAsync(infrastructure);

    /// <summary>Another instance, for which contoso has this identifier.</summary>
    private async Task<AzureDevOpsSdkHost> HostOfAsync(string organisation)
    {
        forge.Organisation = organisation;
        var other = await new AzureDevOpsSdkHost(forge, PersonalTokenHost.StorageIn(folder.CreateSubdirectory(organisation).FullName, "file"), clock).SeededAsync();
        await other.ImportedAsync("2.4.0", Commit, Bytes);
        return other;
    }

    private AzureDevOpsSdkHost Host(string mode) => new(forge, PersonalTokenHost.StorageIn(folder.FullName, mode), clock);

    /// <summary>The one answer of every refusal: it names the API asked and nothing else, no contract, no reason.</summary>
    private static async Task RefusedAsync(AzureDevOpsSdkHost asked, string bearer, string route = AzureDevOpsSdkHost.Contract)
    {
        var (status, body) = await asked.WithAsync(bearer, route);

        Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (status, Reason(body)));
        Assert.Equal(["acme-payments"], JsonDocument.Parse(body).RootElement.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    private async Task<(HttpStatusCode, string)> StatusAndReasonAsync(string route)
    {
        var (status, body) = await host.WithAsync(TokenOf(), route);
        return (status, Reason(body));
    }

    private static string Text(string body, string name) => JsonDocument.Parse(body).RootElement.GetProperty(name).GetString()!;

    private static string Reason(string refusal) => Proposals.Refusal(JsonDocument.Parse(refusal).RootElement)!;

    [GeneratedRegex(@"\{[^}]+\}", RegexOptions.NonBacktracking)]
    private static partial Regex Parameter();
}
