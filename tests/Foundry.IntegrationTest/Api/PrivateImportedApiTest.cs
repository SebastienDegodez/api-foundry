using System.Net;
using System.Text;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.IntegrationTest.Cli;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The routes that start from an API of Microcks, for a person of another team than the one it is private to (A5.3, NFR-A02): Paul, of
/// checkout, reads of api-paiement, private to paiements, the very answer of an API Microcks does not hold; Claire, of paiements, all of it.
/// </summary>
public sealed class PrivateImportedApiTest : IAsyncLifetime
{
    private const string Private = ClaimsReplica.Stock;
    private const string Absent = "api-inconnue";

    private static readonly Dictionary<string, Func<string, (HttpMethod Method, string Route, Func<HttpContent?> Body)>> Routes = new()
    {
        ["the contract"] = api => (HttpMethod.Get, $"/api/microcks/apis/{api}/1.0.0", () => null),
        ["the examples"] = api => (HttpMethod.Post, "/api/proposals/microcks", () => new FormUrlEncodedContent(new Dictionary<string, string> { ["name"] = api, ["version"] = "1.0.0" })),
        ["the examples of scenarios"] = api => (HttpMethod.Post, "/api/proposals/scenarios", () => Scenario(api, "features")),
        ["the check of a scenario"] = api => (HttpMethod.Post, "/api/proposals/scenarios/check", () => Scenario(api, "feature")),
    };

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-private-imported-");
    private readonly LocalAnswers microcks;
    private readonly AssignmentsReplica replica;
    private volatile bool stopped;

    public PrivateImportedApiTest()
    {
        microcks = new(target => stopped ? (503, "{}") : DeletedApiWiringTest.Answer(target));
        replica = new AssignmentsReplica(folder.FullName, new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks.Address,
            ["foundry.team-spaces.directory"] = Path.Combine(folder.FullName, "teams"),
        });
    }

    public static TheoryData<string> Asked => [.. Routes.Keys];

    public async ValueTask InitializeAsync()
    {
        // The seed of the team, without which nothing is generated.
        var settings = Directory.CreateDirectory(Path.Combine(folder.FullName, "teams", "paiements", ".foundry"));
        await File.WriteAllTextAsync(Path.Combine(settings.FullName, "config.yaml"), "seed: 5\n", TestContext.Current.CancellationToken);
        await replica.SeedClaimsAsync();
        await replica.AssignAsync(Private);
        await replica.HideAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await replica.DisposeAsync();
        microcks.Dispose();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task The_list_shows_a_private_API_to_its_team_alone()
    {
        Assert.Equal([Private], await ListedAsync("claire"));
        Assert.Empty(await ListedAsync("paul"));
    }

    [Theory]
    [MemberData(nameof(Asked))]
    public async Task A_route_answers_another_team_as_for_an_API_Microcks_does_not_hold(string route)
    {
        var (hidden, body) = await AskAsync("paul", route, Private);
        var (absent, expected) = await AskAsync("paul", route, Absent);
        var (owned, _) = await AskAsync("claire", route, Private);

        Assert.Equal((HttpStatusCode.NotFound, "ImportedApiNotFound"), (hidden, Proposals.Refusal(JsonDocument.Parse(body).RootElement)));
        Assert.Equal((absent, expected.Replace(Absent, Private, StringComparison.Ordinal)), (hidden, body));
        Assert.True(owned is HttpStatusCode.OK or HttpStatusCode.Created, $"the owner team was answered {owned}");
    }

    // A4.2: nothing of the detail of an API without owner is read nor generated, whatever the route.
    [Theory]
    [MemberData(nameof(Asked))]
    public async Task A_route_says_that_no_team_owns_the_API(string route)
    {
        await replica.ShowAsync(ApiVisibility.Internal);
        var (withdrawn, _) = await replica.SendAsync(HttpMethod.Delete, $"/api/admin/api-assignments?api={Private}", AssignmentsReplica.Administrator);

        var (status, body) = await AskAsync("claire", route, Private);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (withdrawn, status));
        Assert.Equal("ApiWithoutOwner", Proposals.Refusal(JsonDocument.Parse(body).RootElement));
    }

    // A4.2: the audit made while a team owned the API is no longer read, nor does it correct the contract, before the next pass of the catalogue tells it.
    [Theory]
    [InlineData("GET", "findings")]
    [InlineData("GET", "sarif")]
    [InlineData("GET", "correction")]
    [InlineData("POST", "correction/pull-request")]
    public async Task An_audit_says_that_no_team_owns_the_API(string method, string route)
    {
        await replica.ShowAsync(ApiVisibility.Internal);
        var (audited, audits) = await replica.AsAsync("claire", HttpMethod.Post, "/api/audits");
        var key = Assert.Single(audits.GetProperty("contracts").EnumerateArray()).GetProperty("key").GetString()!;
        await replica.SendAsync(HttpMethod.Delete, $"/api/admin/api-assignments?api={Private}", AssignmentsReplica.Administrator);
        await replica.Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of([], DateTimeOffset.UtcNow), TestContext.Current.CancellationToken);

        var (status, refusal) = await replica.AsAsync("claire", new HttpMethod(method), $"/api/audits/{route}?contract={Uri.EscapeDataString(key)}&digest=d1", method == "POST" ? new { } : null);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden, "ApiWithoutOwner"), (audited, status, Proposals.Refusal(refusal)));
    }

    /// <summary>Hidden is told after Microcks answered: a Microcks that does not answer tells the two apart no more than one that does.</summary>
    [Theory]
    [MemberData(nameof(Asked))]
    public async Task A_route_tells_no_private_API_while_Microcks_does_not_answer(string route)
    {
        stopped = true;

        var (hidden, body) = await AskAsync("paul", route, Private);
        var (absent, expected) = await AskAsync("paul", route, Absent);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, hidden);
        Assert.Equal((absent, expected), (hidden, body));
    }

    private async Task<IReadOnlyList<string?>> ListedAsync(string person)
    {
        var (_, listed) = await replica.AsAsync(person, HttpMethod.Get, "/api/microcks/apis");
        return [.. listed.EnumerateArray().Select(api => api.GetProperty("name").GetString())];
    }

    /// <summary>The status and the body, but for the trace of the request.</summary>
    private async Task<(HttpStatusCode Status, string Body)> AskAsync(string person, string route, string api)
    {
        var (method, address, content) = Routes[route](api);
        var (status, body) = await replica.AsAsync(person, method, address, prepare: request => request.Content = content());
        return (status, JsonSerializer.Serialize(body.EnumerateObject().Where(member => member.Name is not ("traceId" or "instance")).ToDictionary(member => member.Name, member => member.Value)));
    }

    private static MultipartFormDataContent Scenario(string api, string field) => new()
    {
        { new StringContent(api), "name" },
        { new StringContent("1.0.0"), "version" },
        { new ByteArrayContent(Encoding.UTF8.GetBytes("Feature: Soldes\n  Scenario: Lire les soldes\n    When GET /soldes\n    Then 200\n")), field, "soldes.feature" },
    };
}
