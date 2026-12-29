using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contract an SDK repository is generated from (EP-007), read by its CI with the OIDC token its forge signs, through the
/// HTTP API of a host on a GitHub Enterprise Server the test holds (<see cref="EnterpriseServer"/>): the last version Foundry
/// imported, and the bytes of the file at its commit; refused to any other run, repository, branch, audience, issuer,
/// signature or time, the refusal telling nothing of the other APIs; and nothing else of the instance opened by that token.
/// </summary>
public sealed partial class SdkContractApiTest : IAsyncLifetime
{
    private const string Contract = "/api/portal/apis/acme-payments/sdk-repositories/csharp/contract";
    private const string Commit = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Earlier = "1a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d";

    /// <summary>A file no reader of text gives back as it is: a byte order mark, line endings of Windows, a byte that is no UTF-8.</summary>
    private static readonly byte[] Bytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("openapi: 3.0.3\r\ninfo: # été\r\n"), 0xE9, 0x0A];

    private readonly ShiftedTime clock = new();
    private EnterpriseServer forge = null!;
    private SdkContractHost host = null!;
    private HttpClient client = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        forge = await EnterpriseServer.StartAsync(Token);
        host = await new SdkContractHost(forge, clock: clock).SeededAsync(Token);
        await host.ImportedAsync("2.3.0", Earlier, "openapi: 3.0.0\n"u8.ToArray(), Token);
        await host.ImportedAsync("2.4.0", Commit, Bytes, Token);
        client = host.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        client.Dispose();
        await host.DisposeAsync();
        await forge.DisposeAsync();
    }

    // AC-01, AC-03
    [Fact]
    public async Task The_CI_of_the_SDK_repository_reads_the_last_version_imported_with_its_repository_and_commit()
    {
        var (status, body) = await AsCiAsync(Contract);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal($$"""{"api":"acme-payments","version":"2.4.0","repository":"payments-team/acme-payments-api","commit":"{{Commit}}","mock":"http://microcks.acme.example:8080/rest/acme-payments/2.4.0","guides":[],"page":{{ContractApiTest.FirstPage(0)}}}""", body.GetRawText());
    }

    // AC-02, AC-04 of the changelog: which changes a guide is published for, and nothing else of the guides.
    [Fact]
    public async Task The_CI_reads_which_changes_of_the_version_have_a_published_guide()
    {
        await host.GuidePublishedAsync(Token);

        var (status, body) = await AsCiAsync(Contract);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""[{"operation":"POST /payments/{paymentId}/refunds","part":"201","location":["body","refundId"],"kind":"property","value":"","sign":"removed"}]""", body.GetProperty("guides").GetRawText());
    }

    // A4.2: the CI is refused as a person is, whichever contract it asks.
    [Fact]
    public async Task The_CI_reads_no_contract_of_an_API_no_team_owns_any_more()
    {
        await host.LeftWithoutOwnerAsync(Token);

        foreach (var route in new[] { Contract, File(Commit) })
        {
            var (status, refusal) = await AsCiAsync(route);
            Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (status, Proposals.Refusal(refusal)));
        }
    }

    // AC-01: the contract of the dispatch, an earlier one included.
    [Fact]
    public async Task The_CI_reads_which_version_the_commit_it_was_triggered_with_is()
    {
        var (status, body) = await AsCiAsync($"{Contract}?repository=payments-team/acme-payments-api&commit={Earlier}");

        Assert.Equal((HttpStatusCode.OK, "2.3.0", Earlier), (status, body.GetProperty("version").GetString(), body.GetProperty("commit").GetString()));
    }

    // AC-01: byte for byte.
    [Fact]
    public async Task The_CI_receives_the_file_of_the_commit_byte_for_byte()
    {
        using var answer = await SendAsync(File(Commit), forge.WorkflowToken(SdkContractHost.Foundry));

        Assert.Equal((HttpStatusCode.OK, "application/yaml"), (answer.StatusCode, answer.Content.Headers.ContentType?.MediaType));
        Assert.Equal(Bytes, await answer.Content.ReadAsByteArrayAsync(Token));
    }

    [Theory]
    [InlineData("payments-team/acme-payments-api", "9999999999999999999999999999999999999999")]
    [InlineData("payments-team/acme-ledger-api", Commit)]
    public async Task A_commit_or_a_repository_Foundry_did_not_import_for_the_API_is_refused_the_same_way(string repository, string commit)
    {
        var (status, refusal) = await AsCiAsync(File(commit, repository));

        Assert.Equal((HttpStatusCode.NotFound, "SdkContractNotImported"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("main", "payments-team/acme-payments-api")]
    [InlineData("3f9c2a1", "payments-team/acme-payments-api")]
    [InlineData("..%2F..%2Fmain", "payments-team/acme-payments-api")]
    [InlineData(Commit, "payments-team/acme-payments-api/../../other")]
    [InlineData(Commit, "")]
    public async Task What_names_no_commit_or_no_repository_is_refused(string commit, string repository)
    {
        var (status, _) = await AsCiAsync(File(commit, repository));

        Assert.Contains(status, (HttpStatusCode[])[HttpStatusCode.BadRequest, HttpStatusCode.NotFound]);
    }

    public static TheoryData<string, string?> OtherRuns => new()
    {
        { "repository_id", "990001" }, // a fork
        { "repository_id", null },
        { "ref", "refs/heads/feature" },
        { "ref", "refs/tags/main" },
        { "ref", "refs/pull/7/merge" },
        { "ref", null },
        { "event_name", "pull_request" },
        { "event_name", "pull_request_target" },
        { "event_name", "issue_comment" },
        { "event_name", "workflow_run" },
        { "event_name", null },
    };

    // Q3
    [Theory]
    [MemberData(nameof(OtherRuns))]
    public async Task Any_other_run_is_refused_whatever_its_subject_says(string claim, string? value)
    {
        var bearer = forge.WorkflowToken(SdkContractHost.Foundry, new Dictionary<string, object?> { [claim] = value });

        foreach (var route in (string[])[Contract, File(Commit)])
        {
            var (status, refusal) = await JsonAsync(route, bearer);
            Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (status, Proposals.Refusal(refusal)));
        }
    }

    // Q3: whoever holds the name now, the identifier Foundry learnt when it followed the first contract is the one it admits.
    [Theory]
    [InlineData("990001")]
    [InlineData("812734")]
    public async Task A_repository_created_again_under_the_same_name_is_refused(string repository)
    {
        forge.CreateAgain(EnterpriseServer.SdkRepository);

        var (status, refusal) = await JsonAsync(Contract, forge.WorkflowToken(SdkContractHost.Foundry, new Dictionary<string, object?> { ["repository_id"] = repository }));

        Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (status, Proposals.Refusal(refusal)));
    }

    // Anyone may send a token no key of the issuer signed: it is told at once, whatever their number.
    [Fact]
    public async Task Tokens_of_unknown_keys_have_the_keys_read_once_in_a_while_and_wait_for_nothing()
    {
        Assert.Equal(HttpStatusCode.OK, (await AsCiAsync(Contract)).Status);
        var before = forge.IssuerReadings;
        using var other = RSA.Create(2048);
        var watch = System.Diagnostics.Stopwatch.StartNew();

        for (var sent = 0; sent < 10; sent++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await RefusedAsNoTokenAsync(forge.WorkflowToken(SdkContractHost.Foundry, credentials: EnterpriseServer.Unknown(other, "unknown-" + sent)));
        }

        Assert.InRange(forge.IssuerReadings - before, 0, 1);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(8), "ten refusals took " + watch.Elapsed);
    }

    /// <summary>The calls of one reading the issuer answers 503 to: the library that reads it asks once more at once.</summary>
    private const int AReading = 2;

    [Fact]
    public async Task While_the_issuer_does_not_answer_it_is_asked_once_in_a_while_whatever_the_number_of_requests()
    {
        forge.IssuerDown = true;
        var bearer = forge.WorkflowToken(SdkContractHost.Foundry);

        var answers = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => SendAsync(Contract, bearer)));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode));
        Assert.Equal(AReading, forge.IssuerReadings);
        clock.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await JsonAsync(Contract, bearer)).Status);
        Assert.Equal(2 * AReading, forge.IssuerReadings);
    }

    [Theory]
    [InlineData("acme-ledger")]
    [InlineData("acme-unknown")]
    public async Task The_contract_of_another_API_is_refused_the_same_way_whether_it_exists_or_not(string api)
    {
        var (status, refusal) = await AsCiAsync($"/api/portal/apis/{api}/sdk-repositories/csharp/contract");

        Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (status, Proposals.Refusal(refusal)));
        Assert.Equal([api], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    // A client is generated in Go, an SDK repository is not.
    [Theory]
    [InlineData("")]
    [InlineData("/" + Commit + "?repository=payments-team/acme-payments-api")]
    public async Task No_contract_is_read_for_an_SDK_in_a_language_without_repositories(string file)
    {
        var (status, refusal) = await AsCiAsync("/api/portal/apis/acme-payments/sdk-repositories/go/contract" + file);

        Assert.Equal((HttpStatusCode.BadRequest, "ClientLanguageNotAvailable"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("aud", "https://github.com/payments-team")]
    [InlineData("aud", "https://foundry.acme.example.evil.example")]
    [InlineData("aud", null)]
    [InlineData("iss", "https://token.actions.githubusercontent.com")]
    [InlineData("exp", 1_700_000_000L)]
    [InlineData("exp", null)]
    [InlineData("nbf", 4_000_000_000L)]
    public async Task A_token_for_another_audience_of_another_issuer_or_out_of_its_time_is_no_token(string claim, object? value) =>
        await RefusedAsNoTokenAsync(forge.WorkflowToken(SdkContractHost.Foundry, new Dictionary<string, object?> { [claim] = value }));

    [Fact]
    public async Task A_token_the_issuer_did_not_sign_is_no_token()
    {
        using var other = RSA.Create(2048);
        var signed = forge.WorkflowToken(SdkContractHost.Foundry);
        var payload = signed.Split('.')[1];

        await RefusedAsNoTokenAsync(forge.WorkflowToken(SdkContractHost.Foundry, credentials: forge.Forged(other)));
        await RefusedAsNoTokenAsync(forge.WorkflowToken(SdkContractHost.Foundry, credentials: forge.PublicKeyAsSecret()));
        await RefusedAsNoTokenAsync(Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""") + "." + payload + ".");
        await RefusedAsNoTokenAsync(signed[..^8] + "AAAAAAAA");
    }

    // The address of Foundry with or without its closing slash is the same audience.
    [Fact]
    public async Task The_address_of_Foundry_is_the_audience_with_or_without_its_closing_slash()
    {
        using var answer = await SendAsync(Contract, forge.WorkflowToken(SdkContractHost.Foundry + "/"));

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task Without_its_public_address_Foundry_accepts_no_token_of_a_CI()
    {
        await using var unnamed = await new SdkContractHost(forge, publicAddress: null).SeededAsync(Token);
        await unnamed.ImportedAsync("2.4.0", Commit, Bytes, Token);
        using var other = unnamed.CreateClient();
        using var request = Request(Contract, forge.WorkflowToken(string.Empty));

        using var answer = await other.SendAsync(request, Token);

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    [Fact]
    public async Task While_the_forge_publishes_no_keys_the_CI_is_asked_to_come_back_and_never_accepted()
    {
        forge.IssuerDown = true;

        using var answer = await SendAsync(Contract, forge.WorkflowToken(SdkContractHost.Foundry));
        var refusal = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(Token)).RootElement;

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "IdentityProviderUnavailable"), (answer.StatusCode, Proposals.Refusal(refusal)));
        Assert.NotNull(answer.Headers.RetryAfter);

        forge.IssuerDown = false;
        clock.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal(HttpStatusCode.OK, (await AsCiAsync(Contract)).Status);
    }

    [Fact]
    public async Task A_key_the_forge_changed_is_read_again_and_the_former_one_no_longer_accepted()
    {
        var former = forge.WorkflowToken(SdkContractHost.Foundry);
        Assert.Equal(HttpStatusCode.OK, (await JsonAsync(Contract, former)).Status);

        forge.RotateKey();
        clock.Advance(TimeSpan.FromSeconds(61));

        Assert.Equal(HttpStatusCode.OK, (await AsCiAsync(Contract)).Status);
        await RefusedAsNoTokenAsync(former);
    }

    [Fact]
    public async Task A_forge_that_does_not_answer_is_a_temporary_failure()
    {
        forge.Down = true;

        var (status, refusal) = await AsCiAsync(Contract);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "SdkRepositoryForgeUnavailable"), (status, Proposals.Refusal(refusal)));
    }

    // Q3: this identity opens the contracts a pipeline reads and nothing else.
    [Fact]
    public async Task The_token_of_the_CI_opens_no_other_route()
    {
        var bearer = forge.WorkflowToken(SdkContractHost.Foundry);
        var endpoints = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.TrimStart('/').StartsWith("api", StringComparison.Ordinal))
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Select(method => (Method: method, Route: "/" + endpoint.RoutePattern.RawText!.TrimStart('/'))))
            .ToList();
        var opened = new List<string>();
        foreach (var (method, route) in endpoints)
        {
            using var request = Request(Parameter().Replace(route, "acme-payments"), bearer, new HttpMethod(method));
            using var answer = await client.SendAsync(request, Token);
            if (answer.StatusCode != HttpStatusCode.Unauthorized)
            {
                opened.Add(method + " " + route);
            }
        }

        Assert.True(endpoints.Count > 100, "only " + endpoints.Count + " routes");
        Assert.Equal(["GET /api/portal/apis/{name}/pipeline-contract", "GET /api/portal/apis/{name}/sdk-repositories/{language}/contract", "GET /api/portal/apis/{name}/sdk-repositories/{language}/contract/{commit}"], opened.Order(StringComparer.Ordinal));
    }

    // AC-01: the command line of a person of the owner team reads it too, another team does not.
    [Fact]
    public async Task A_person_of_the_owner_team_reads_the_contract_and_another_team_does_not()
    {
        var (owner, _) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Contract, "payments-team"));
        var (other, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, Contract, "checkout-team"));

        Assert.Equal(HttpStatusCode.OK, owner);
        Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (other, Proposals.Refusal(refusal)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Contract, Token)).StatusCode);
    }

    // A6.5: this route signs a person in once more; their agent, connected for loyalty, stays the agent.
    [Theory]
    [InlineData("payments-team,loyalty", "SdkContractReserved")]
    [InlineData("payments-team", "AgentSpaceClosed")]
    public async Task An_agent_reads_no_contract_beyond_the_space_its_person_connected_it_for(string groups, string reason)
    {
        const string Issuer = "https://id.acme.example";
        PersonAgent agent = new(new PersonId(Issuer, "claire"), AgentClient.Named("claude-code")!);
        AgentJournal journal = new(host.Services.GetRequiredService<IAgentLines>());
        await journal.RecordAsync(new RoleDecisionId(Guid.NewGuid()), agents => agents.Present(agent, clock.GetUtcNow()), Token);
        await journal.RecordAsync(
            new RoleDecisionId(Guid.NewGuid()),
            agents => agents.Answer(agent, AgentAnswer.Connection(new AgentRights(new TokenScope(new("loyalty"), TokenAbility.Reading), null)), new RoleTrace("Karim", clock.GetUtcNow())), Token);

        foreach (var route in new[] { Contract, File(Commit) })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, route);
            request.Headers.Add(TestIdentity.Header, groups);
            request.Headers.Add(TestIdentity.SubjectHeader, "claire");
            request.Headers.Add(TestIdentity.IssuerHeader, Issuer);
            request.Headers.Add("X-Foundry-Agent", AgentReference.Of(agent).Text);

            using var answer = await client.SendAsync(request, Token);

            using var refusal = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(Token));
            Assert.Equal((HttpStatusCode.Forbidden, reason), (answer.StatusCode, Proposals.Refusal(refusal.RootElement)));
        }
    }

    private static string File(string commit, string repository = EnterpriseServer.ContractRepository) =>
        $"{Contract}/{commit}?repository={Uri.EscapeDataString(repository)}";

    private async Task RefusedAsNoTokenAsync(string bearer)
    {
        using var answer = await SendAsync(Contract, bearer);
        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    private Task<(HttpStatusCode Status, JsonElement Body)> AsCiAsync(string route) => JsonAsync(route, forge.WorkflowToken(SdkContractHost.Foundry));

    private async Task<(HttpStatusCode Status, JsonElement Body)> JsonAsync(string route, string bearer)
    {
        using var answer = await SendAsync(route, bearer);
        var text = await answer.Content.ReadAsStringAsync(Token);
        return (answer.StatusCode, text.StartsWith('{') ? JsonDocument.Parse(text).RootElement : default);
    }

    private async Task<HttpResponseMessage> SendAsync(string route, string bearer)
    {
        using var request = Request(route, bearer);
        return await client.SendAsync(request, Token);
    }

    private static HttpRequestMessage Request(string route, string bearer, HttpMethod? method = null)
    {
        var request = new HttpRequestMessage(method ?? HttpMethod.Get, route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        return request;
    }

    [GeneratedRegex(@"\{[^}]+\}", RegexOptions.NonBacktracking)]
    private static partial Regex Parameter();
}
