using System.Net;
using System.Text;
using System.Text.Json;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Forges;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The card of the agent of an API over HTTP, from the file beside its contract to the answer: Microcks imports api-facture from a file of
/// acme/checkout-api, the repository of checkout, where the card is. Both servers are one <see cref="LocalAnswers"/>.
/// </summary>
public sealed class AgentCardApiTest : IDisposable
{
    private const string Route = "/api/portal/apis/api-facture/agent-card";

    private const string Valid = """
        {"name":"Agent factures","description":"Explique une facture.","version":"1.0.0","capabilities":{},"defaultInputModes":["text/plain"],"defaultOutputModes":["text/plain"],
        "supportedInterfaces":[{"url":"https://factures.example.com/agent","protocolBinding":"JSONRPC","protocolVersion":"1.0"}],
        "securitySchemes":{"cle":{"apiKeySecurityScheme":{"location":"header","name":"X-Api-Key"}},"certificat":{"mtlsSecurityScheme":{}}},
        "skills":[{"id":"expliquer","name":"Expliquer","description":"Explique une ligne.","tags":["facture"]}]}
        """;

    private const string Card = """
        {"name":"Agent factures","description":"Explique une facture.","version":"1.0.0","changedAt":"2026-12-20T09:00:00+00:00",
        "skills":[{"id":"expliquer","name":"Expliquer","description":"Explique une ligne.","tags":["facture"]}],
        "addresses":[{"url":"https://factures.example.com/agent","protocol":"JSONRPC","protocolVersion":"1.0"}],
        "authentication":[{"name":"cle","kind":"apiKey","detail":"X-Api-Key (header)"},{"name":"certificat","kind":"mutualTls","detail":null}]}
        """;

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-agent-card-api-");
    private readonly LocalAnswers servers;
    private string written = Valid;

    public AgentCardApiTest() => servers = new LocalAnswers(Answer);

    public void Dispose()
    {
        servers.Dispose();
        folder.Delete(recursive: true);
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task S1_the_card_beside_the_contract_is_read_after_a_pass_and_stays_once_broken_its_owners_told_what_to_correct(string storage)
    {
        await using var replica = await SeededAsync(storage);
        var (_, before) = await replica.SendAsync(HttpMethod.Get, Route, "paiements");
        await PassAsync(replica);
        var (status, published) = await replica.SendAsync(HttpMethod.Get, Route, "paiements");
        var (_, found) = await replica.SendAsync(HttpMethod.Get, "/api/portal/search?q=expliquer", "paiements");
        written = "{}";
        await PassAsync(replica);
        var (_, raw) = await replica.SendAsync(HttpMethod.Get, Route + ".json", "paiements");
        var (_, others) = await replica.SendAsync(HttpMethod.Get, Route, "paiements");
        var (_, owners) = await replica.SendAsync(HttpMethod.Get, Route, "checkout");

        var owner = published.GetProperty("owner").GetRawText();
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("checkout", owner, StringComparison.Ordinal);
        var skill = Assert.Single(found.GetProperty("results").EnumerateArray());
        Assert.Equal(("skill", "api-facture", "Expliquer"), (skill.GetProperty("kind").GetString(), skill.GetProperty("api").GetString(), skill.GetProperty("skill").GetString()));
        Assert.Equal(Valid, raw.GetRawText());
        AssertJson("{\"owner\":" + owner + ",\"card\":null,\"refused\":null}", before);
        AssertJson("{\"owner\":" + owner + ",\"card\":" + Card + ",\"refused\":null}", published);
        AssertJson(published.GetRawText(), others);
        AssertJson("{\"owner\":" + owner + ",\"card\":" + Card + """
            ,"refused":{"file":"agent-card.json","faults":[{"place":"name","expected":"text"},{"place":"description","expected":"text"},{"place":"version","expected":"text"},
            {"place":"capabilities","expected":"object"},{"place":"defaultInputModes","expected":"filledList"},{"place":"defaultOutputModes","expected":"filledList"},
            {"place":"supportedInterfaces","expected":"filledList"},{"place":"skills","expected":"filledList"}]}}
            """, owners);
    }

    [Fact]
    public async Task An_unknown_API_and_one_without_owner_are_refused_and_nobody_reads_signed_out()
    {
        await using var replica = await SeededAsync("file");

        var (unknown, noApi) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-inconnue/agent-card", "checkout");
        var (unowned, noOwner) = await replica.SendAsync(HttpMethod.Get, "/api/portal/apis/api-paiement/agent-card", "checkout");
        var (unread, noCard) = await replica.SendAsync(HttpMethod.Get, Route + ".json", "checkout");
        using var client = replica.CreateClient();
        using var signedOut = await client.GetAsync(new Uri(Route, UriKind.Relative), Token);

        Assert.Equal((HttpStatusCode.NotFound, "ApiNotInCatalogue"), (unknown, Proposals.Refusal(noApi)));
        Assert.Equal((HttpStatusCode.Forbidden, "ApiWithoutOwner"), (unowned, Proposals.Refusal(noOwner)));
        Assert.Equal((HttpStatusCode.NotFound, "AgentCardNotFound"), (unread, Proposals.Refusal(noCard)));
        Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The pass the host runs, whole.</summary>
    private static Task PassAsync(AssignmentsReplica replica) => CatalogueModule.ProjectionPassOf(replica.Services)(PassId.New(), Token);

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
        "/api/v3/repos/acme/checkout-api/contents/apis?ref=main" => (200, $$"""[{"type":"file","name":"openapi.yaml","sha":"cc33","size":9},{"type":"file","name":"agent-card.json","sha":"{{BlobId.Of(written).Value}}","size":{{written.Length}}}]"""),
        _ when target == "/api/v3/repos/acme/checkout-api/git/blobs/" + BlobId.Of(written).Value => (200, JsonSerializer.Serialize(new { content = Convert.ToBase64String(Encoding.UTF8.GetBytes(written)) })),
        _ when target.StartsWith("/api/v3/repos/acme/checkout-api/commits?", StringComparison.Ordinal) => (200, """[{"commit":{"committer":{"date":"2026-12-20T09:00:00Z"}}}]"""),
        _ => (200, "[]"),
    };
}
