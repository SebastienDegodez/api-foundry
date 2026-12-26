using System.Net;
using System.Text.Json;
using Foundry.IntegrationTest.Forges;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The pipelines trusted to read the contract of an API, through the HTTP API (EP-007), their tokens signed by a GitHub Enterprise Server the test holds:
/// Inès, who manages acme-payments, authorises the one of a repository of her team and revokes it, on every replica from the next call on; that pipeline
/// reads the contract of acme-payments and nothing else, and no other run does.
/// </summary>
public sealed class TrustedPipelinesApiTest : IAsyncLifetime
{
    private const string Route = "/api/portal/apis/acme-payments/trusted-pipelines";
    private const string DocsRoute = Route + "/" + TrustedPipelinesHost.Docs;
    private const string Contract = "/api/portal/apis/acme-payments/pipeline-contract";
    private const string SdkContract = "/api/portal/apis/acme-payments/sdk-repositories/csharp/contract";
    private const string Admin = "/api/admin/trusted-pipelines";
    private const string Sdk = """{"api":"acme-payments","forge":"GitHub","repository":"payments-team/acme-payments-sdk-dotnet","person":"Thomas","at":"2027-01-02T09:00:00+00:00","sdk":true,"suspended":false}""";
    private const string DocsLine = """{"api":"acme-payments","forge":"GitHub","repository":"payments-team/acme-payments-docs","person":"ines","at":"2027-01-12T09:00:00+00:00","sdk":false,"suspended":false}""";
    private const string DocsAdded = """{"person":"ines","at":"2027-01-12T09:00:00+00:00","api":"acme-payments","repository":"payments-team/acme-payments-docs","authorised":true}""";
    private static readonly object Docs = new { repository = TrustedPipelinesHost.Docs };

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-trusted-pipelines-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private EnterpriseServer forge = null!;

    public async ValueTask InitializeAsync()
    {
        forge = await EnterpriseServer.StartAsync(TestContext.Current.CancellationToken);
        forge.Ids[TrustedPipelinesHost.Docs] = TrustedPipelinesHost.DocsId;
        forge.Ids["checkout-team/order-web"] = 812802;
    }

    public async ValueTask DisposeAsync()
    {
        await forge.DisposeAsync();
        folder.Delete(recursive: true);
    }

    // AC-02, AC-05: two replicas on one state, the second one reading what the first one decides.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task The_manager_of_an_API_authorises_a_pipeline_then_revokes_it_on_every_replica(string mode)
    {
        await using var first = await Host(mode).SeededAsync();
        await using var second = Host(mode);
        var (before, _, _) = await second.AsPipelineAsync(HttpMethod.Get, Contract);

        var (added, list) = await first.AsAsync("ines", HttpMethod.Post, Route, new { repository = " Payments-Team/acme-payments-docs " });
        var (read, contract, type) = await second.AsPipelineAsync(HttpMethod.Get, Contract);
        var (ledger, refused, _) = await second.AsPipelineAsync(HttpMethod.Get, "/api/portal/apis/acme-ledger/pipeline-contract");
        clock.Advance(TimeSpan.FromDays(3));
        var (revoked, left) = await first.AsAsync("ines", HttpMethod.Delete, DocsRoute);
        var (after, refusal, _) = await second.AsPipelineAsync(HttpMethod.Get, Contract);

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (before, added));
        Assert.Equal($$"""{"readable":true,"manageable":true,"pipelines":[{{DocsLine}},{{Sdk}}],"decisions":[{{DocsAdded}}]}""", list.GetRawText());
        Assert.Equal((HttpStatusCode.OK, "application/yaml"), (read, type));
        Assert.Contains("title: acme-payments", contract, StringComparison.Ordinal);
        Assert.Contains("microcks.acme.example", contract, StringComparison.Ordinal);
        Assert.DoesNotContain("prod.acme.example", contract, StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.Forbidden, "PipelineNotTrusted"), (ledger, Reason(refused)));
        Assert.Equal(HttpStatusCode.OK, revoked);
        Assert.Equal(
            $$"""{"readable":true,"manageable":true,"pipelines":[{{Sdk}}],"decisions":[{"person":"ines","at":"2027-01-15T09:00:00+00:00","api":"acme-payments","repository":"payments-team/acme-payments-docs","authorised":false},{{DocsAdded}}]}""",
            left.GetRawText());
        Assert.Equal((HttpStatusCode.Forbidden, "PipelineNotTrusted"), (after, Reason(refusal)));
    }

    public static TheoryData<string, string?> OtherRuns => new()
    {
        { "repository_id", "990001" }, // a fork, whatever name it claims
        { "repository_id", null },
        { "repository", null },
        { "repository", "checkout-team/order-web" },
        { "ref", "refs/heads/feature" },
        { "ref", "refs/tags/main" },
        { "ref", null },
        { "event_name", "pull_request" },
        { "event_name", "pull_request_target" },
        { "event_name", "workflow_run" },
        { "event_name", null },
    };

    [Theory]
    [MemberData(nameof(OtherRuns))]
    public async Task Any_other_run_is_refused(string claim, string? value)
    {
        await using var host = await AuthorisedAsync();

        var (status, refusal, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract, new Dictionary<string, object?> { [claim] = value });

        Assert.Equal((HttpStatusCode.Forbidden, "PipelineNotTrusted"), (status, Reason(refusal)));
    }

    [Theory]
    [InlineData("aud", "https://github.com/payments-team")]
    [InlineData("aud", "https://other-foundry.acme.example")]
    [InlineData("iss", "https://token.actions.githubusercontent.com")]
    [InlineData("exp", 1_700_000_000L)]
    [InlineData("exp", null)]
    public async Task A_token_for_another_audience_of_another_issuer_or_out_of_its_time_is_no_token(string claim, object? value)
    {
        await using var host = await AuthorisedAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await host.AsPipelineAsync(HttpMethod.Get, Contract, new Dictionary<string, object?> { [claim] = value })).Status);
    }

    // The identifiers decide: a repository created again under the name, then the same one moved to another account.
    [Fact]
    public async Task A_repository_deleted_and_created_again_or_transferred_reads_nothing_more()
    {
        await using var host = await AuthorisedAsync();
        forge.CreateAgain(TrustedPipelinesHost.Docs);
        var (again, _, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract, new Dictionary<string, object?> { ["repository_id"] = "990001" });
        var (former, _, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract);

        forge.Ids["other-org/acme-payments-docs"] = TrustedPipelinesHost.DocsId;
        var (moved, _, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract, new Dictionary<string, object?> { ["repository"] = "other-org/acme-payments-docs" });
        forge.Ids["payments-team/docs"] = TrustedPipelinesHost.DocsId;
        var (renamed, _, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract, new Dictionary<string, object?> { ["repository"] = "payments-team/docs" });

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.OK), (again, former, moved, renamed));
    }

    // The token of a run started before the renaming still carries the former name.
    [Fact]
    public async Task A_repository_renamed_is_followed_by_its_identifier_from_its_former_name_too()
    {
        await using var host = await AuthorisedAsync();
        forge.Rename(TrustedPipelinesHost.Docs, "payments-team/docs");

        var (former, contract, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract);
        var limited = forge.Tokens.Last();
        var (now, _, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract, new Dictionary<string, object?> { ["repository"] = "payments-team/docs" });
        var (added, list) = await host.AsAsync("ines", HttpMethod.Post, "/api/portal/apis/acme-ledger/trusted-pipelines", Docs);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK), (former, now, added));
        Assert.Contains("title: acme-payments", contract, StringComparison.Ordinal);
        Assert.Equal("""{"repository_ids":[812801],"permissions":{"contents":"read"}}""", limited);
        Assert.Equal("payments-team/docs", list.GetProperty("pipelines")[0].GetProperty("repository").GetString());
    }

    // A redirection to another host, to another route or to no identifier is not followed: no token of the App leaves for there.
    [Theory]
    [InlineData("{other}/api/v3/repositories/812801")]
    [InlineData("{forge}/repositories/812801")]
    [InlineData("{forge}/api/v3/repos/payments-team/docs")]
    [InlineData("{forge}/api/v3/repositories/812801/x")]
    [InlineData("{forge}/api/v3/repositories/-812801")]
    public async Task A_former_name_that_leads_anywhere_else_than_to_an_identifier_of_the_same_API_is_read_nowhere(string place)
    {
        await using var other = await EnterpriseServer.StartAsync(TestContext.Current.CancellationToken);
        other.Ids[TrustedPipelinesHost.Docs] = TrustedPipelinesHost.DocsId;
        await using var host = await AuthorisedAsync();
        forge.Rename(TrustedPipelinesHost.Docs, "payments-team/docs");
        forge.Renamed[TrustedPipelinesHost.Docs] = place.Replace("{other}", other.Address, StringComparison.Ordinal).Replace("{forge}", forge.Address, StringComparison.Ordinal);
        var asked = forge.Tokens.Count;

        var (status, refusal, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract);
        var (added, notReadable) = await host.AsAsync("ines", HttpMethod.Post, "/api/portal/apis/acme-ledger/trusted-pipelines", Docs);

        Assert.Equal((HttpStatusCode.Forbidden, "PipelineNotTrusted"), (status, Reason(refusal)));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PipelineRepositoryNotReadable"), (added, Proposals.Refusal(notReadable)));
        Assert.Equal((asked, 0), (forge.Tokens.Count, other.Tokens.Count));
    }

    // AC-03: whoever does not manage the API, an agent, a call out of the page, and a pipeline trusted with it.
    [Theory]
    [InlineData("POST", Route)]
    [InlineData("DELETE", DocsRoute)]
    public async Task Only_a_person_who_manages_the_API_signed_in_to_the_page_authorises_and_revokes(string method, string route)
    {
        await using var host = await AuthorisedAsync();
        var (verb, body) = (new HttpMethod(method), method == "POST" ? Docs : null);

        var (karim, reader) = await host.AsAsync("karim", verb, route, body);
        var (olga, stranger) = await host.AsAsync("olga", verb, route, body);
        var (agent, byAgent) = await host.AsAsync("ines", verb, route, body, request => request.Headers.Add(TestIdentity.AgentSpaceHeader, "payments-team"));
        var (undated, notThePage) = await host.AsAsync("ines", verb, route, body, request => request.Headers.Remove(TestIdentity.IssuedAtHeader));
        var (pipeline, _, _) = await host.AsPipelineAsync(verb, route);
        var (_, created) = await host.AsAsync("ines", HttpMethod.Post, PersonalTokenHost.Route, new { name = "poste", space = "payments-team", permission = "proposal", days = 30 });
        var (token, byToken, _) = await host.WithAsync(verb, route, created.GetProperty("token").GetString()!);
        var (_, list) = await host.AsAsync("ines", HttpMethod.Get, Route);

        Assert.Equal((HttpStatusCode.Forbidden, "ApiManagementMissing"), (karim, Proposals.Refusal(reader)));
        Assert.Equal((HttpStatusCode.Forbidden, "PipelinesReserved"), (olga, Proposals.Refusal(stranger)));
        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (agent, Proposals.Refusal(byAgent)));
        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (undated, Proposals.Refusal(notThePage)));
        Assert.Equal(HttpStatusCode.Unauthorized, pipeline);
        Assert.Equal((HttpStatusCode.Forbidden, "PersonalTokenNotAccepted"), (token, Reason(byToken)));
        Assert.Equal((2, 1), (list.GetProperty("pipelines").GetArrayLength(), list.GetProperty("decisions").GetArrayLength()));
    }

    // AC-01, AC-03: Karim reads without changing, Olga learns nothing, and the list of every API is the administrators'.
    [Fact]
    public async Task Each_reads_what_is_theirs()
    {
        await using var host = await AuthorisedAsync();

        var (_, karim) = await host.AsAsync("karim", HttpMethod.Get, Route);
        var (_, olga) = await host.AsAsync("olga", HttpMethod.Get, Route);
        var (thomas, all) = await host.AsAsync("thomas", HttpMethod.Get, Admin);
        var (ines, notAdministrator) = await host.AsAsync("ines", HttpMethod.Get, Admin);
        var (person, notAPipeline) = await host.AsAsync("ines", HttpMethod.Get, Contract);

        Assert.Equal((true, false), (karim.GetProperty("readable").GetBoolean(), karim.GetProperty("manageable").GetBoolean()));
        Assert.Equal("""{"readable":false,"manageable":false,"pipelines":[],"decisions":[]}""", olga.GetRawText());
        Assert.Equal(HttpStatusCode.OK, thomas);
        Assert.Equal(2, all.GetProperty("pipelines").GetArrayLength());
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (ines, Proposals.Refusal(notAdministrator)));
        Assert.Equal((HttpStatusCode.Forbidden, "PipelineNotTrusted"), (person, Proposals.Refusal(notAPipeline)));
    }

    // AC-04
    [Fact]
    public async Task A_repository_of_another_team_that_Foundry_cannot_read_or_already_authorised_is_refused()
    {
        await using var host = await AuthorisedAsync();

        var (bound, notBound) = await host.AsAsync("ines", HttpMethod.Post, Route, new { repository = "checkout-team/order-web" });
        var (absent, notReadable) = await host.AsAsync("ines", HttpMethod.Post, Route, new { repository = "payments-team/unknown" });
        var (twice, already) = await host.AsAsync("thomas", HttpMethod.Post, Route, Docs);
        var (nothing, unnamed) = await host.AsAsync("ines", HttpMethod.Post, Route, new { });
        var (gone, notAuthorised) = await host.AsAsync("ines", HttpMethod.Delete, Route + "/payments-team/unknown");
        forge.Down = true;
        var (silent, unavailable) = await host.AsAsync("ines", HttpMethod.Post, Route, new { repository = "payments-team/other" });
        var (down, stopped, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PipelineRepositoryNotBound"), (bound, Proposals.Refusal(notBound)));
        Assert.StartsWith("checkout-team/order-web n'est pas un dépôt de l'espace qui possède l'API", notBound.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PipelineRepositoryNotReadable"), (absent, Proposals.Refusal(notReadable)));
        Assert.StartsWith("Foundry ne peut pas lire payments-team/unknown sur GitHub", notReadable.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.Conflict, "PipelineAlreadyAuthorised"), (twice, Proposals.Refusal(already)));
        Assert.StartsWith("payments-team/acme-payments-docs est déjà autorisé", already.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.BadRequest, "RepositoryLocationInvalid"), (nothing, Proposals.Refusal(unnamed)));
        Assert.Equal((HttpStatusCode.NotFound, "PipelineNotAuthorised"), (gone, Proposals.Refusal(notAuthorised)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "PipelineForgeUnavailable"), (silent, Proposals.Refusal(unavailable)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "PipelineForgeUnavailable"), (down, Reason(stopped)));
    }

    // The SDK repository keeps its own route; revoked, it reads nothing there, and is told nothing of the revocation.
    [Fact]
    public async Task The_pipeline_of_the_SDK_repository_is_revoked_and_authorised_again()
    {
        await using var host = await Host("file").SeededAsync();
        await File.WriteAllTextAsync(Path.Combine(folder.CreateSubdirectory("decisions/.client-generation").FullName, "sdk-contracts.jsonl"),
            $$"""{"id":"{{Guid.NewGuid():N}}","api":"acme-payments","language":"csharp","version":"2.4.0","forge":"github","repository":"{{EnterpriseServer.ContractRepository}}","path":"{{EnterpriseServer.ContractPath}}","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","sdkRepository":"812734","at":"2026-12-20T09:00:00Z"}""" + "\n",
            TestContext.Current.CancellationToken);
        var ci = new Dictionary<string, object?> { ["repository"] = EnterpriseServer.SdkRepository, ["repository_id"] = "812734", ["event_name"] = "schedule" };
        var (before, _, _) = await host.AsPipelineAsync(HttpMethod.Get, SdkContract, ci);
        var (general, _, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract, ci);

        var (revoked, _) = await host.AsAsync("ines", HttpMethod.Delete, Route + "/" + EnterpriseServer.SdkRepository);
        var (after, refusal, _) = await host.AsPipelineAsync(HttpMethod.Get, SdkContract, ci);
        await host.AsAsync("ines", HttpMethod.Post, Route, new { repository = EnterpriseServer.SdkRepository });
        var (again, _, _) = await host.AsPipelineAsync(HttpMethod.Get, SdkContract, ci);

        // Revoked once more, then given again by an administrator.
        clock.Advance(TimeSpan.FromHours(1));
        await host.AsAsync("ines", HttpMethod.Delete, Route + "/" + EnterpriseServer.SdkRepository);
        clock.Advance(TimeSpan.FromHours(1));
        var (given, _) = await host.AsAsync("thomas", HttpMethod.Put, "/api/admin/sdk-repositories/acme-payments/csharp", new { repository = EnterpriseServer.SdkRepository });
        var (restored, _, _) = await host.AsPipelineAsync(HttpMethod.Get, SdkContract, ci);
        var (_, list) = await host.AsAsync("ines", HttpMethod.Get, Route);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden, HttpStatusCode.OK), (before, general, revoked));
        Assert.Equal((HttpStatusCode.Forbidden, "SdkContractReserved"), (after, Reason(refusal)));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK), (again, given, restored));
        Assert.Equal("2027-01-12T11:00:00+00:00", list.GetProperty("pipelines")[0].GetProperty("at").GetString());
    }

    [Fact]
    public async Task A_journal_nobody_can_read_trusts_nobody()
    {
        await using var host = await AuthorisedAsync();
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "trusted-pipelines.jsonl"), "{\"step\":\"suspended\"}\n", TestContext.Current.CancellationToken);

        var (list, unreadable) = await host.AsAsync("thomas", HttpMethod.Get, Admin);
        var (pipeline, refusal, _) = await host.AsPipelineAsync(HttpMethod.Get, Contract);
        var (sdk, stopped, _) = await host.AsPipelineAsync(HttpMethod.Get, SdkContract);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TrustedPipelinesUnreadable"), (list, Proposals.Refusal(unreadable)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TrustedPipelinesUnreadable"), (pipeline, Reason(refusal)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TrustedPipelinesUnreadable"), (sdk, Reason(stopped)));
    }

    // The token of the forge is asked for this repository alone, to read only.
    [Fact]
    public async Task Foundry_reads_the_repository_with_a_token_limited_to_it()
    {
        await using var host = await AuthorisedAsync();

        Assert.Equal("""{"repositories":["acme-payments-docs"],"permissions":{"contents":"read"}}""", JsonSerializer.Serialize(JsonDocument.Parse(forge.Tokens.Last()).RootElement));
    }

    private static string Reason(string refusal) => Proposals.Refusal(JsonDocument.Parse(refusal).RootElement)!;

    private TrustedPipelinesHost Host(string mode) => new(forge, PersonalTokenHost.StorageIn(folder.FullName, mode), clock);

    /// <summary>An instance where Inès authorised the documentation repository for acme-payments.</summary>
    private async Task<TrustedPipelinesHost> AuthorisedAsync()
    {
        var host = await Host("file").SeededAsync();
        var (status, _) = await host.AsAsync("ines", HttpMethod.Post, Route, Docs);
        Assert.Equal(HttpStatusCode.OK, status);
        return host;
    }
}
