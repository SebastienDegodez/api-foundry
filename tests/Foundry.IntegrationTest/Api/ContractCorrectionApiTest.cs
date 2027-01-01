using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The contract correction and contract changes routes of the HTTP host (EP-014-S05): the repository is audit-team's
/// primary source, its Microcks copy a secondary never corrected; the repository's contract opens its pull request on the
/// branch it was read from, as previewed, journaled for the overview; another team space corrects nothing.
/// </summary>
public sealed class ContractCorrectionApiTest
{
    private const string Groups = "audit-team,claims-team";

    // E2.4: the Microcks copy of Order API is a secondary source, compared, never corrected.
    [Fact]
    public async Task The_Microcks_copy_is_a_secondary_source_and_is_never_corrected()
    {
        using var host = new ContractAuditHost();
        await ContractAuditApiTest.Audit(host, "audit-team");
        var contract = Uri.EscapeDataString("microcks:Order API-1.3.yaml");

        var refusal = await (await host.SendAsync(HttpMethod.Get, "/api/audits/correction?contract=" + contract, Groups, team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.Conflict, "ContractIsSecondarySource");
        Assert.Equal(["microcks:Order API-1.3.yaml", "git:openapi.yaml"], refusal.GetProperty("parameters").Strings());
        await (await host.SendAsync(HttpMethod.Post, "/api/audits/correction/pull-request?digest=abc&contract=" + contract, Groups, team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.Conflict, "ContractIsSecondarySource");
    }

    // E2.4, E1.13: the contract of the team's repository goes back to that repository and branch, as previewed, and the
    // opening is journaled apart from the decisions, so that the overview lists it.
    [Fact]
    public async Task The_repository_contract_opens_its_pull_request_on_the_branch_it_was_read_from()
    {
        using var host = new ContractAuditHost();
        await ContractAuditApiTest.Audit(host, "audit-team");

        var preview = await (await host.SendAsync(HttpMethod.Get, "/api/audits/correction?contract=git:openapi.yaml", Groups, team: "audit-team")).JsonAsync();
        Assert.Equal("git:openapi.yaml", preview.GetProperty("contract").GetString());
        Assert.Equal("Order API", preview.GetProperty("apiName").GetString());
        Assert.Equal("openapi.yaml", preview.GetProperty("path").GetString());
        Assert.Equal("github", preview.GetProperty("target").GetProperty("forge").GetString());
        Assert.Equal("payments/order-api", preview.GetProperty("target").GetProperty("repository").GetString());
        Assert.Equal("main", preview.GetProperty("target").GetProperty("base").GetString());
        Assert.True(preview.GetProperty("corrected").GetInt64() > 0);
        Assert.Contains("ADDED", preview.GetProperty("diff").Strings("kind"));
        Assert.Contains("corrected", preview.GetProperty("corrections").Strings("outcome"));
        Assert.Contains("openapi.yaml", preview.GetProperty("title").GetString(), StringComparison.Ordinal);
        Assert.Contains("nadia", preview.GetProperty("body").GetString(), StringComparison.Ordinal);
        Assert.Equal("diff.classifier v1", preview.GetProperty("compatibility").GetProperty("algorithm").GetString());
        Assert.True(preview.GetProperty("checks").TryGetProperty("deliverable", out _));
        var digest = preview.GetProperty("digest").GetString()!;

        var opened = await host.SendAsync(HttpMethod.Post, "/api/audits/correction/pull-request?contract=git:openapi.yaml&digest=" + digest, Groups, team: "audit-team");

        Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
        Assert.Equal(new Uri(ContractAuditHost.PullRequest), opened.Headers.Location);
        var view = await opened.JsonAsync();
        Assert.Equal(ContractAuditHost.PullRequest, view.GetProperty("address").GetString());
        Assert.Equal(preview.GetProperty("branch").GetString(), view.GetProperty("branch").GetString());
        // This host is connected to no forge that closes: found by the identifier its opening gave, it stays open.
        using var closed = await host.SendAsync(HttpMethod.Delete, "/api/audits/correction/pull-request/" + view.GetProperty("id").GetString(), Groups, team: "audit-team");
        Assert.Equal(["GitHub"], (await closed.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "ForgeUnavailable")).GetProperty("parameters").Strings());
        var changes = (await (await host.SendAsync(HttpMethod.Get, "/api/contract-changes", Groups, team: "audit-team")).JsonAsync()).GetProperty("changes");
        var change = Assert.Single(changes.EnumerateArray());
        Assert.Equal("correction", change.GetProperty("change").GetString());
        Assert.Equal("openapi.yaml", change.GetProperty("file").GetString());
        Assert.Equal(ContractAuditHost.PullRequest, change.GetProperty("address").GetString());
        Assert.Equal("nadia", change.GetProperty("reviewer").GetString());
        Assert.EndsWith("Z", change.GetProperty("openedAt").GetString(), StringComparison.Ordinal);
        Assert.Empty((await (await host.SendAsync(HttpMethod.Get, "/api/contract-changes", Groups, team: "claims-team")).JsonAsync()).GetProperty("changes").EnumerateArray());
    }

    // E1.15: a line pushed to main between the preview and the pull request changes the fixed contract: refused.
    [Fact]
    public async Task A_contract_changed_on_main_since_the_preview_opens_no_pull_request()
    {
        using var host = new ContractAuditHost();
        await ContractAuditApiTest.Audit(host, "audit-team");
        var digest = (await (await host.SendAsync(HttpMethod.Get, "/api/audits/correction?contract=git:openapi.yaml", Groups, team: "audit-team")).JsonAsync())
            .GetProperty("digest").GetString();
        host.RepositoryContract += "# pushed since the preview\n";

        await (await host.SendAsync(HttpMethod.Post, "/api/audits/correction/pull-request?contract=git:openapi.yaml&digest=" + digest, Groups, team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.Conflict, "ContractCorrectionOutdated");
        Assert.Empty((await (await host.SendAsync(HttpMethod.Get, "/api/contract-changes", Groups, team: "audit-team")).JsonAsync()).GetProperty("changes").EnumerateArray());
    }

    // E1.15: a request naming no digest is malformed.
    [Theory]
    [InlineData("")]
    [InlineData("&digest=")]
    [InlineData("&digest=%20")]
    public async Task A_request_naming_no_digest_opens_no_pull_request(string digest)
    {
        using var host = new ContractAuditHost();
        await ContractAuditApiTest.Audit(host, "audit-team");

        var refusal = await (await host.SendAsync(HttpMethod.Post, "/api/audits/correction/pull-request?contract=git:openapi.yaml" + digest, Groups, team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.BadRequest, "PreviewDigestMissing");
        Assert.Equal("the request names no digest of the preview it opens: preview it, then open the pull request from that preview", refusal.GetProperty("detail").GetString());
    }

    // §11 Isolation: another team space finds no audit to correct.
    [Fact]
    public async Task Another_team_space_corrects_nothing()
    {
        using var host = new ContractAuditHost();
        await ContractAuditApiTest.Audit(host, "audit-team");

        await (await host.SendAsync(HttpMethod.Get, "/api/audits/correction?contract=git:openapi.yaml", Groups, team: "claims-team"))
            .AssertRefusedAsync(HttpStatusCode.NotFound, "ContractAuditNotFound");
        await (await host.SendAsync(HttpMethod.Post, "/api/audits/correction/pull-request?contract=git:openapi.yaml&digest=abc", Groups, team: "claims-team"))
            .AssertRefusedAsync(HttpStatusCode.NotFound, "ContractAuditNotFound");
    }

    // §11 Isolation: a caller naming a team space they are not a member of corrects nothing.
    [Fact]
    public async Task A_caller_outside_the_named_team_space_opens_no_pull_request()
    {
        using var host = new ContractAuditHost();
        await ContractAuditApiTest.Audit(host, "audit-team");

        await (await host.SendAsync(HttpMethod.Post, "/api/audits/correction/pull-request?contract=git:openapi.yaml&digest=abc", "claims-team", team: "audit-team"))
            .AssertRefusedAsync(HttpStatusCode.Forbidden, "NotATeamSpaceMember");
        Assert.Empty((await (await host.SendAsync(HttpMethod.Get, "/api/contract-changes", Groups, team: "audit-team")).JsonAsync()).GetProperty("changes").EnumerateArray());
    }
}
