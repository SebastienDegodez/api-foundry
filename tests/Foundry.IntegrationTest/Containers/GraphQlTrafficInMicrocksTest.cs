using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.IntegrationTest.Api;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The examples of a GraphQL API from its traffic (E2.3, #1193), from the calls its service exported to the mock, against a real Microcks:
/// the team opens the candidates of the API Microcks serves, accepts them and downloads the APIExamples file; Microcks imports it beside
/// the schema and answers the very calls that were observed, as their client wrote them, with the answers that were observed.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class GraphQlTrafficInMicrocksTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>, IDisposable
{
    private const string Team = "payments-team";
    private const string Name = "claims-graph-traffic";
    private const string Schema = """
        # microcksId: claims-graph-traffic : 1.0.0
        type Query { claim(number: String): Claim party(id: ID): Party printed(by: String): Printed }
        type Mutation { declareClaim(policy: String): Claim! }
        type Claim { number: String! status: String! amount: Float policy: Policy }
        type Policy { number: String! holder: String }
        type Printed { at: String id: ID day: String token: String }
        interface Party { name: String! }
        type Person implements Party { name: String! birthYear: Int }
        type Company implements Party { name: String! siret: String }
        """;

    private static readonly (string Sent, string Answered)[] Calls =
    [
        ("""{"query":"query One($n: String) { claim(number: $n) { number amount policy { holder } } }","variables":{"n":"CLM-2026-0001"}}""",
            """{"data":{"claim":{"number":"CLM-2026-0001","amount":120.5,"policy":{"holder":"Ana \"Zoé\""}}}}"""),
        ("""{"query":"mutation($p: String) { declareClaim(policy: $p) { number status } }","variables":{"p":"POL-1"}}""",
            """{"data":{"declareClaim":{"number":"CLM-2026-0002","status":"DECLARED"}}}"""),
        ("""{"query":"{ claim(number: \"CLM-2026-0003\") { ...F } } fragment F on Claim { number status policy { holder } }"}""",
            """{"data":{"claim":{"number":"CLM-2026-0003","status":"DECIDED","policy":null}}}"""),
        ("""{"query":"query($i: ID = \"9\") { party(id: $i) { __typename ...P } } fragment P on Company { name siret }","variables":{"i":"9"}}""",
            """{"data":{"party":{"__typename":"Company","name":"ACME","siret":"S-1"}}}"""),
        ("""{"query":"{ claim(number: \"CLM-2026-0009\") { number status } }"}""",
            """{"data":{"claim":null},"errors":[{"message":"Accès refusé","path":["claim"],"extensions":{"code":"FORBIDDEN"}}]}"""),
        ("""{"query":"mutation { declareClaim(policy: \"POL-9\") { number } }"}""",
            """{"data":null,"errors":[{"message":"Panne","path":["declareClaim"]}]}"""),
        ("""{"query":"{ party(id: \"0\") { __typename } }"}""", """{"errors":[{"message":"Panne"}]}"""),
    ];

    /// <summary>A case of its own, but of the arguments of the first: the mock could only give one of the two.</summary>
    private const string Unknown = """{"query":"{ claim(number: \"CLM-2026-0001\") { number status } }"}""";

    /// <summary>Dates, an identifier and a token that change at every call.</summary>
    private const string Printed = """{"query":"{ printed(by: \"Ines\") { at id day token } }"}""";

    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("foundry-graphql-traffic-");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => directory.Delete(recursive: true);

    [Fact]
    public async Task Microcks_answers_the_observed_calls_with_the_observed_answers()
    {
        var schema = Path.Combine(directory.FullName, Name + ".graphql");
        await File.WriteAllTextAsync(schema, Schema, Token);
        infrastructure.Microcks.ImportAsMainArtifact(schema);
        using var host = new TeamHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));

        host.Export(Team, Name, [.. Calls.Select(call => new TrafficCall("POST", "/graphql", 200, call.Answered) { RequestBody = call.Sent }), new TrafficCall("POST", "/graphql", 200, """{"data":{"claim":null}}""") { RequestBody = Unknown },
            new TrafficCall("POST", "/graphql", 200, """{"data":{"printed":{"at":"2026-12-04T09:30:00Z","id":"3f6c2a9e-1b7d-4c2e-9a41-0d5b8e7f1c23","day":"2026-12-04","token":"kDJV4s1VsqNfR7YKvn5e1rko"}}}""") { RequestBody = Printed },
            new TrafficCall("POST", "/graphql", 200, """{"data":{"printed":{"at":"2026-12-05T10:31:00Z","id":"8ab99dbf-c8d8-4ff0-aa9e-18b0259449b7","day":"2026-12-05","token":"aDJV4s1VsqNfR7YKvn5e1rkp"}}}""") { RequestBody = Printed },
            new TrafficCall("POST", "/graphql", 200, """{"data":{"claim":null}}""")]);
        var listed = await SendAsync(host, HttpMethod.Get, "/api/traffic/candidates");
        var proposal = await SendAsync(host, HttpMethod.Post, "/api/traffic/candidates", new { apiName = Name, apiVersion = "1.0.0" });
        infrastructure.Microcks.ImportAsSecondaryArtifact(await DeliveredAsync(host, proposal));

        var api = listed.GetProperty("apis").EnumerateArray().Single(api => api.GetProperty("apiName").GetString() == Name);
        Assert.Equal((8, 4, 1, true), (api.GetProperty("candidates").GetInt32(), api.GetProperty("operations").GetInt32(), api.GetProperty("sameArguments").GetInt32(), api.GetProperty("changeable").GetBoolean()));
        Assert.Equal("""[{"reason":"no-request-body","calls":1}]""", api.GetProperty("unread").GetRawText());
        Assert.Equal("GRAPHQL", proposal.GetProperty("protocol").GetString());
        foreach (var (sent, answered) in Calls)
        {
            var given = await AskAsync(sent);
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(answered), given), given.ToJsonString() + " instead of " + answered);
        }

        var printed = (await AskAsync(Printed))["data"]!["printed"]!;
        Assert.InRange(DateTimeOffset.Parse(printed["at"]!.GetValue<string>(), CultureInfo.InvariantCulture), DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.True(Guid.TryParse(printed["id"]!.GetValue<string>(), out _));
        Assert.InRange(DateOnly.ParseExact(printed["day"]!.GetValue<string>(), "yyyy-MM-dd", CultureInfo.InvariantCulture), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)));
        Assert.Matches("^[A-Za-z0-9]{24}$", printed["token"]!.GetValue<string>());
    }

    /// <summary>The APIExamples file of the ZIP archive, once every candidate is accepted.</summary>
    private async Task<string> DeliveredAsync(FoundryHost host, JsonElement proposal)
    {
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        foreach (var item in proposal.GetProperty("items").EnumerateArray())
        {
            await SendAsync(host, HttpMethod.Post, route + "/items/accept", new { operation = item.GetProperty("operation").GetString(), itemName = item.GetProperty("itemName").GetString() });
        }

        await SendAsync(host, HttpMethod.Post, route + "/approval");
        using var answer = await host.SendAsync(HttpMethod.Get, route + "/archive", Team);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        await using var archive = new ZipArchive(await answer.Content.ReadAsStreamAsync(Token));
        var entry = Assert.Single(archive.Entries);
        var path = Path.Combine(directory.FullName, entry.Name);
        await entry.ExtractToFileAsync(path, overwrite: true, Token);
        return path;
    }

    private static async Task<JsonElement> SendAsync(FoundryHost host, HttpMethod method, string route, object? json = null)
    {
        using var answer = await host.SendAsync(method, route, Team, json);
        var text = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.IsSuccessStatusCode, route + ": " + answer.StatusCode + " " + text);
        return JsonDocument.Parse(text).RootElement;
    }

    private async Task<JsonNode> AskAsync(string body)
    {
        using var client = new HttpClient();
        using var sent = new StringContent(body, Encoding.UTF8, "application/json");
        using var answer = await client.PostAsync(new Uri(infrastructure.Microcks.GetHttpEndpoint(), "/graphql/" + Name + "/1.0.0"), sent, Token);
        var text = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.StatusCode == HttpStatusCode.OK, body + ": " + answer.StatusCode + " " + text);
        return JsonNode.Parse(text)!;
    }

    /// <summary>Foundry reading that Microcks, the API assigned to the team.</summary>
    private sealed class TeamHost(string microcks) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { [Name] = Team };

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { ["foundry.microcks.url"] = microcks };
    }
}
