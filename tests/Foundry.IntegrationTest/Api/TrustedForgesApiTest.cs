using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The organisations of Azure DevOps Foundry trusts, through the HTTP API (EP-007), in files and in SQLite, their issuers served by the test: Thomas, who
/// administers the instance, declares contoso and withdraws it; what no issuer answers for is never kept; nobody else reads nor writes any of it.
/// </summary>
public sealed class TrustedForgesApiTest : IAsyncLifetime
{
    private const string Route = "/api/admin/trusted-forges";
    private const string Contoso = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913";
    private const string Unknown = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914";
    private const string Administrators = "foundry-admins";
    private const string Empty = """{"forges":[],"decisions":[]}""";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-trusted-forges-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));
    private PipelineIssuers issuers = null!;

    public async ValueTask InitializeAsync() => issuers = await PipelineIssuers.StartAsync(Contoso);

    public async ValueTask DisposeAsync()
    {
        await issuers.DisposeAsync();
        folder.Delete(recursive: true);
    }

    // AC-01, AC-04: declared, still there after a restart, then withdrawn; the journal keeps both.
    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task An_administrator_declares_an_organisation_then_withdraws_it(string mode)
    {
        await using (var host = Host(mode))
        {
            var (status, declared) = await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = Contoso.ToUpperInvariant() });

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal($$"""{"forge":"Azure DevOps","name":"contoso","organisation":"{{Contoso}}","issuer":"{{issuers.Address}}/{{Contoso}}","person":"thomas","at":"2027-01-12T09:00:00+00:00"}""",
                Assert.Single(declared.GetProperty("forges").EnumerateArray()).GetRawText());
        }

        clock.Advance(TimeSpan.FromDays(3));
        await using var restarted = Host(mode);
        var (_, kept) = await SendAsync(restarted, HttpMethod.Get, Route);
        var (again, already) = await SendAsync(restarted, HttpMethod.Post, Route, new { name = "contoso-fr", organisation = Contoso });
        var (withdrawn, left) = await SendAsync(restarted, HttpMethod.Delete, $"{Route}/{Contoso}");
        var (gone, absent) = await SendAsync(restarted, HttpMethod.Delete, $"{Route}/{Contoso}");

        Assert.Equal(1, kept.GetProperty("forges").GetArrayLength());
        Assert.Equal((HttpStatusCode.Conflict, "ForgeOrganisationAlreadyDeclared", "cette organisation est déjà déclarée, sous le nom contoso"), (again, Proposals.Refusal(already), Detail(already)));
        Assert.Equal(HttpStatusCode.OK, withdrawn);
        Assert.Equal($$"""
            {"forges":[],"decisions":[{"person":"thomas","at":"2027-01-15T09:00:00+00:00","name":"contoso","organisation":"{{Contoso}}","declared":false},{"person":"thomas","at":"2027-01-12T09:00:00+00:00","name":"contoso","organisation":"{{Contoso}}","declared":true}]}
            """, left.GetRawText());
        Assert.Equal((HttpStatusCode.NotFound, "ForgeOrganisationNotDeclared"), (gone, Proposals.Refusal(absent)));
    }

    // AC-03, and what is no organisation at all: nothing is kept.
    [Fact]
    public async Task An_organisation_no_issuer_answers_for_is_not_found_and_not_kept()
    {
        await using var host = Host("file");

        var (status, refusal) = await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = Unknown });
        var asked = issuers.Asked;
        var (address, unreadable) = await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = issuers.Address + "/" + Contoso });
        var (nameless, unnamed) = await SendAsync(host, HttpMethod.Post, Route, new { organisation = Contoso });
        var (other, notDeclared) = await SendAsync(host, HttpMethod.Delete, $"{Route}/contoso");
        var (_, list) = await SendAsync(host, HttpMethod.Get, Route);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ForgeOrganisationNotFound"), (status, Proposals.Refusal(refusal)));
        Assert.StartsWith("organisation introuvable", Detail(refusal), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ForgeOrganisationIdUnreadable"), (address, Proposals.Refusal(unreadable)));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ForgeOrganisationNameUnreadable"), (nameless, Proposals.Refusal(unnamed)));
        Assert.Equal((HttpStatusCode.NotFound, "ForgeOrganisationNotDeclared"), (other, Proposals.Refusal(notDeclared)));
        Assert.Equal((1, 1), (asked, issuers.Asked));
        Assert.Equal(Empty, list.GetRawText());
    }

    // The issuer sends to another of its addresses, which would answer: Foundry does not go there. Then nothing listens at all.
    [Fact]
    public async Task A_redirection_is_not_followed_and_an_issuer_that_does_not_answer_is_no_unknown_organisation()
    {
        await using var host = Host("file");
        issuers.Moved = true;
        var (moved, mismatch) = await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = Contoso });
        await issuers.DisposeAsync();
        var (down, unreachable) = await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = Contoso });
        var (_, list) = await SendAsync(host, HttpMethod.Get, Route);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ForgeIssuerMismatch"), (moved, Proposals.Refusal(mismatch)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "ForgeIssuerUnreachable"), (down, Proposals.Refusal(unreachable)));
        Assert.Equal(Empty, list.GetRawText());
    }

    // AC-02, principle 7: Inès, an agent of Thomas, a call that does not come from the page, and a personal token of an administrator.
    [Theory]
    [InlineData("GET", Route)]
    [InlineData("POST", Route)]
    [InlineData("DELETE", Route + "/" + Contoso)]
    public async Task Only_an_administrator_signed_in_to_the_page_reads_or_decides(string method, string route)
    {
        await using var host = Host("file");
        await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = Contoso });
        var body = method == "POST" ? new { name = "fabrikam", organisation = Unknown } : null;
        var (_, created, _) = await host.AsKarimAsync(HttpMethod.Post, PersonalTokenHost.Route, new { name = "tout", space = "paiements", permission = "proposal", days = 30 }, $"paiements,{Administrators}");

        var (ines, notAdministrator) = await SendAsync(host, new HttpMethod(method), route, body, groups: "paiements");
        var (agent, byAgent) = await SendAsync(host, new HttpMethod(method), route, body, request => request.Headers.Add(TestIdentity.AgentSpaceHeader, "paiements"));
        var (undated, notThePage) = await SendAsync(host, new HttpMethod(method), route, body, request => request.Headers.Remove(TestIdentity.IssuedAtHeader));
        var (token, byToken, _) = await host.WithAsync(created.GetProperty("token").GetString()!, new HttpMethod(method), route, body);
        var (_, list) = await SendAsync(host, HttpMethod.Get, Route);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (ines, Proposals.Refusal(notAdministrator)));
        Assert.DoesNotContain("contoso", notAdministrator.GetRawText(), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (agent, Proposals.Refusal(byAgent)));
        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (undated, Proposals.Refusal(notThePage)));
        Assert.Equal((HttpStatusCode.Forbidden, "PersonalTokenNotAccepted"), (token, Proposals.Refusal(byToken)));
        Assert.Equal((1, 1, 1), (issuers.Asked, list.GetProperty("forges").GetArrayLength(), list.GetProperty("decisions").GetArrayLength()));
    }

    [Fact]
    public async Task A_journal_nobody_can_read_trusts_nobody_and_stops_nothing_else()
    {
        await using var host = Host("file");
        await SendAsync(host, HttpMethod.Post, Route, new { name = "contoso", organisation = Contoso });
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "trusted-forges.jsonl"), "{\"step\":\"suspended\"}\n", TestContext.Current.CancellationToken);

        var (status, refusal) = await SendAsync(host, HttpMethod.Get, Route);
        var (withdrawal, stopped) = await SendAsync(host, HttpMethod.Delete, $"{Route}/{Contoso}");
        var (spaces, _) = await SendAsync(host, HttpMethod.Get, "/api/admin/team-spaces");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TrustedForgesUnreadable"), (status, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "TrustedForgesUnreadable"), (withdrawal, Proposals.Refusal(stopped)));
        Assert.Equal(HttpStatusCode.OK, spaces);
    }

    [Fact]
    public void An_address_of_the_issuers_that_is_not_https_stops_the_start()
    {
        using var host = new PersonalTokenHost(Settings("file", "http://vstoken.acme.example"), clock);

        var refused = Assert.ThrowsAny<ArgumentException>(host.CreateClient);

        Assert.Contains("foundry.azure-devops.pipelines-issuer must be an https address", refused.Message, StringComparison.Ordinal);
    }

    private static string? Detail(JsonElement refusal) => refusal.GetProperty("detail").GetString();

    private Dictionary<string, string> Settings(string mode, string address) =>
        new(PersonalTokenHost.StorageIn(folder.FullName, mode)) { ["foundry.azure-devops.pipelines-issuer"] = address };

    private PersonalTokenHost Host(string mode) => new(Settings(mode, issuers.Address), clock);

    /// <summary>What Thomas, an administrator of the instance unless other groups are given, asks signed in to the page.</summary>
    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(PersonalTokenHost host, HttpMethod method, string route, object? body = null,
        Action<HttpRequestMessage>? prepare = null, string groups = Administrators)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        request.Headers.Remove("Accept-Language");
        request.Headers.Add("Accept-Language", "fr");
        request.Headers.Add(TestIdentity.SubjectHeader, "thomas");
        request.Headers.Add(TestIdentity.EmailHeader, "thomas@acme.example");
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        prepare?.Invoke(request);
        return await Proposals.SendAsync(client, request);
    }
}
