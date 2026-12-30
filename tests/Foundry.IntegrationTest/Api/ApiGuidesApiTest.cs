using System.Net;
using System.Text;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Forges;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The guides of an API over HTTP, from the folder beside its contract to the answer: Microcks imports api-facture from a file of
/// acme/checkout-api, the repository of checkout, where one guide was merged. Both servers are one <see cref="LocalAnswers"/>.
/// </summary>
public sealed class ApiGuidesApiTest : IDisposable
{
    private const string Route = "/api/portal/apis/api-facture/guides";
    private const string Text = "# Première facture\n\n<script>alert(1)</script>\n";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-guides-api-");
    private readonly LocalAnswers servers;

    public ApiGuidesApiTest() => servers = new LocalAnswers(Answer);

    public void Dispose()
    {
        servers.Dispose();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_guide_merged_beside_the_contract_is_read_after_a_pass(string storage)
    {
        await using var replica = await SeededAsync(storage);
        var (_, before) = await replica.SendAsync(HttpMethod.Get, Route, "paiements");
        await replica.Services.GetRequiredService<KeepApiGuidesUseCase>().HandleAsync(new KeepApiGuidesCommand(PassId.New()), Token);

        var (listed, guides) = await replica.SendAsync(HttpMethod.Get, Route, "paiements");
        var (opened, guide) = await replica.SendAsync(HttpMethod.Get, Route + "/01-premi%C3%A8re.md/text", "paiements");

        const string Outline = "\"name\":\"01-première.md\",\"title\":\"Première facture\",\"changedAt\":\"2026-12-20T09:00:00+00:00\"";
        var owner = guides.GetProperty("owner").GetRawText();
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, 0), (listed, opened, before.GetProperty("guides").GetArrayLength()));
        Assert.Contains("checkout", owner, StringComparison.Ordinal);
        AssertJson("{\"owner\":" + owner + ",\"guides\":[{" + Outline + "}],\"leftOut\":null,\"sharedWithPrivate\":false}", guides);
        AssertJson("{\"owner\":" + owner + "," + Outline + ",\"text\":" + JsonSerializer.Serialize(Text) + "}", guide);
    }

    [Fact]
    public async Task An_unknown_API_an_API_without_owner_and_an_unknown_guide_are_refused_and_nobody_reads_signed_out()
    {
        await using var replica = await SeededAsync("file");

        var (unknown, noApi) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-inconnue/guides", "checkout");
        var (unowned, noOwner) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/guides", "checkout");
        var (missing, noGuide) = await replica.SendAsync(HttpMethod.Get, Route + "/02.md/text", "checkout");
        using var client = replica.CreateClient();
        using var signedOut = await client.GetAsync(new Uri(Route, UriKind.Relative), Token);

        Assert.Equal((HttpStatusCode.NotFound, "ApiNotInCatalogue"), (unknown, Proposals.Refusal(noApi)));
        Assert.Equal((HttpStatusCode.Forbidden, "ApiWithoutOwner"), (unowned, Proposals.Refusal(noOwner)));
        Assert.Equal((HttpStatusCode.NotFound, "ApiGuideNotFound", """["api-facture","02.md"]"""), (missing, Proposals.Refusal(noGuide), noGuide.GetProperty("parameters").GetRawText()));
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
    }

    [Fact]
    public async Task An_agent_reads_the_guides_in_Markdown_from_the_list_the_title_and_the_context_of_the_API()
    {
        await using var replica = await SeededAsync("file");
        await replica.Services.GetRequiredService<KeepApiGuidesUseCase>().HandleAsync(new KeepApiGuidesCommand(PassId.New()), Token);

        var list = await MarkdownAsync(replica, Route + ".md");
        var guide = await MarkdownAsync(replica, Route + ".md?title=%20premi%C3%A8re%20FACTURE%20");
        var api = await MarkdownAsync(replica, "/api/portal/apis/api-facture/context.md");
        using var signedOut = replica.CreateClient();
        var context = await signedOut.GetAsync(new Uri(Route + ".md", UriKind.Relative), Token);

        Assert.Contains("Première facture\n01-première.md\n", list, StringComparison.Ordinal);
        Assert.Equal(list, await MarkdownAsync(replica, Route + ".md?title=%20"));
        Assert.EndsWith("```text\n" + Text + "```\n", guide, StringComparison.Ordinal);
        Assert.EndsWith(list[list.IndexOf("## Guides\n", StringComparison.Ordinal)..], api, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, context.StatusCode);
    }

    private static async Task<string> MarkdownAsync(AssignmentsReplica replica, string route)
    {
        using var client = replica.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, route, "paiements");
        using var response = await client.SendAsync(request, Token);
        Assert.Equal((HttpStatusCode.OK, "text/markdown"), (response.StatusCode, response.Content.Headers.ContentType?.MediaType));
        Assert.True(response.Headers.CacheControl?.NoStore);
        return await response.Content.ReadAsStringAsync(Token);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static void AssertJson(string expected, JsonElement actual)
    {
        using var parsed = JsonDocument.Parse(expected);
        Assert.True(JsonElement.DeepEquals(parsed.RootElement, actual), actual.GetRawText());
    }

    private async Task<AssignmentsReplica> SeededAsync(string storage)
    {
        var replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string>(PersonalTokenHost.StorageIn(folder.FullName, storage))
        {
            ["foundry.microcks.url"] = servers.Address,
            ["foundry.github.url"] = servers.Address + "/api/v3",
            ["foundry.github-app.id"] = GitHubSimulation.AppId,
            ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
        });
        await replica.SeedAsync();
        return replica;
    }

    private (int Status, string Body) Answer(string target) => target switch
    {
        _ when target.StartsWith("/api/services?page=0", StringComparison.Ordinal) => (200, """[{"id":"s1","name":"api-facture","version":"1.0.0","type":"REST"}]"""),
        _ when target.StartsWith("/api/jobs?page=0", StringComparison.Ordinal) => (200,
            $$"""[{"id":"1","name":"factures","repositoryUrl":"{{servers.Address}}/acme/checkout-api/raw/main/apis/openapi.yaml","mainArtifact":true,"active":true,"serviceRefs":[{"serviceId":"s1","name":"api-facture","version":"1.0.0"}]}]"""),
        _ when target.StartsWith("/api/keycloak", StringComparison.Ordinal) => (200, """{"enabled":false}"""),
        "/api/v3/repos/acme/checkout-api/installation" => (200, """{"id":1,"permissions":{"contents":"write"}}"""),
        "/api/v3/app/installations/1/access_tokens" => (201, """{"token":"installation-token"}"""),
        "/api/v3/repos/acme/checkout-api/contents/apis/guides?ref=main" => (200, """[{"type":"file","name":"01-première.md","sha":"aa11","size":48}]"""),
        "/api/v3/repos/acme/checkout-api/git/blobs/aa11" => (200, JsonSerializer.Serialize(new { content = Convert.ToBase64String(Encoding.UTF8.GetBytes(Text)) })),
        _ when target.StartsWith("/api/v3/repos/acme/checkout-api/commits?", StringComparison.Ordinal) => (200, """[{"commit":{"committer":{"date":"2026-12-20T09:00:00Z"}}}]"""),
        _ => (200, "[]"),
    };
}
