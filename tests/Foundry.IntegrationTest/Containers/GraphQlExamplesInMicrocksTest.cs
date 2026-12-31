using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Microcks.Testcontainers;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The examples of a GraphQL API (E1.11, EP-001-S24), from their generation to the mock, against a real Microcks 1.16.0: Inès uploads the
/// schema, corrects an example, rejects one, accepts the others and downloads the APIExamples file; Microcks imports it beside the schema and
/// answers each example with its own answer, sent the query and the variables the file holds. Where an argument is an enumeration or an input
/// type, the mock always gives the first example, as the review warned. The command line gives, from the file or from Microcks, the file of the
/// screen byte for byte.
/// </summary>
public sealed class GraphQlExamplesInMicrocksTest(FoundryHost host) : IClassFixture<FoundryHost>, IAsyncLifetime
{
    private const string Nominal = "nominal";
    private const string Rejected = "boundary.values stars 5";

    private const string Schema = """
        # microcksId: films-graph-examples : 1.0.0
        directive @constraint(min: Int, max: Int) on ARGUMENT_DEFINITION
        type Query {
          film(id: ID! = "F-1", lang: String = "fr & é"): Film
          rated(stars: Int! @constraint(min: 1, max: 5)): Rated
          priced(price: Float! @constraint(min: 1, max: 3)): Rated!
          byGenre(genre: Genre!): [Rated!]!
          search(text: String): [SearchResult!]!
          node(id: ID! = "N-1"): Node
          open: Boolean!
        }
        type Mutation {
          addReview(filmId: ID!, review: ReviewInput!): Rated
          rate(id: ID! = "F-2", stars: Int! = 4): Rated
        }
        interface Node { id: ID! }
        type Film implements Node { id: ID! genre: Genre similar: [Film!] sequel: Film rated: Rated }
        type Rated { stars: Int! seen: Boolean! }
        input ReviewInput { stars: Int! }
        enum Genre { DRAMA COMEDY }
        union SearchResult = Rated | Film
        """;

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-graphql-examples-").FullName;
    private MicrocksContainer? microcks;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private MicrocksContainer Microcks => microcks ?? throw new InvalidOperationException("Microcks is not started.");

    public async ValueTask InitializeAsync()
    {
        microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .Build();
        await microcks.StartAsync(Token);
    }

    public async ValueTask DisposeAsync()
    {
        await (microcks?.DisposeAsync() ?? ValueTask.CompletedTask);
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public async Task Microcks_imports_the_file_Ines_delivers_and_answers_each_of_its_examples()
    {
        var file = Path.Combine(directory, "films-graph-examples.graphql");
        await File.WriteAllTextAsync(file, Schema, Token);

        var proposal = await GenerateAsync();
        Assert.Equal("GRAPHQL", proposal.GetProperty("protocol").GetString());
        Assert.Equal(["QUERY byGenre"], proposal.GetProperty("notices").EnumerateArray().Select(notice => notice.GetProperty("operation").GetString()));
        Assert.Equal(await ByTheCommandLineAsync(file, "file"), Assert.Single(proposal.GetProperty("files").EnumerateArray()).GetProperty("content").GetString());
        var delivered = await ReviewedAsync(proposal);

        Microcks.ImportAsMainArtifact(file);
        Assert.Equal(await ByTheCommandLineAsync("microcks:films-graph-examples:1.0.0", "microcks"), await ByTheCommandLineAsync(file, "again"));
        Microcks.ImportAsSecondaryArtifact(delivered);

        var examples = await ExamplesOfAsync(delivered);
        var held = await new MicrocksRestExamples(Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous())
            .ExamplesOfAsync(ApiIdentity.Of("films-graph-examples", "1.0.0"), Token);
        Assert.All(examples, example => Assert.True(held.Holds(new ReviewItemKey(new OperationKey(example.Operation), new ItemName(example.Name))), example.Operation + " " + example.Name));
        Assert.False(held.Holds(new ReviewItemKey(new OperationKey("QUERY rated"), new ItemName(Rejected))));

        Assert.Equal(["QUERY film", "QUERY rated", "QUERY priced", "QUERY byGenre", "QUERY search", "QUERY node", "QUERY open", "MUTATION addReview", "MUTATION rate"],
            examples.Select(example => example.Operation).Distinct());
        foreach (var example in examples)
        {
            var expected = example.Operation == "QUERY byGenre" ? examples.First(first => first.Operation == example.Operation) : example;
            var answered = await AskAsync(example.Request);
            Assert.True(JsonNode.DeepEquals(expected.Response, answered), $"{example.Operation} {example.Name}: {answered.ToJsonString()} instead of {expected.Response.ToJsonString()}");
        }

        Assert.Equal(9, examples.Single(example => example is { Operation: "QUERY film" }).Response["data"]!["film"]!["rated"]!["stars"]!.GetValue<int>());
    }

    private async Task<JsonElement> GenerateAsync()
    {
        using var form = new MultipartFormDataContent { { new ByteArrayContent(Encoding.UTF8.GetBytes(Schema)), "contract", "films-graph-examples.graphql" } };
        foreach (var technique in Techniques)
        {
            form.Add(new StringContent(technique), "technique");
        }

        return await SendAsync(HttpMethod.Post, "/api/proposals", form, HttpStatusCode.Created);
    }

    private static readonly string[] Techniques = ["nominal", "boundary-values", "equivalence-partitions"];

    /// <summary>The APIExamples file of the ZIP archive, once a value of the nominal of the film is corrected, one example rejected and the others accepted.</summary>
    private async Task<string> ReviewedAsync(JsonElement proposal)
    {
        var route = "/api/proposals/" + proposal.GetProperty("proposalId").GetString();
        await SendAsync(HttpMethod.Post, route + "/items/correct", JsonContent.Create(new { operation = "QUERY film", itemName = Nominal, path = "response.body.data.film.rated.stars", value = "9" }));
        await SendAsync(HttpMethod.Post, route + "/items/reject", JsonContent.Create(new { operation = "QUERY rated", itemName = Rejected, reason = "unlikely" }));
        foreach (var item in proposal.GetProperty("items").EnumerateArray().Where(item => item.GetProperty("itemName").GetString() != Rejected))
        {
            await SendAsync(HttpMethod.Post, route + "/items/accept", JsonContent.Create(new { operation = item.GetProperty("operation").GetString(), itemName = item.GetProperty("itemName").GetString() }));
        }

        await SendAsync(HttpMethod.Post, route + "/approval", null);
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Get, route + "/archive");
        using var answer = await client.SendAsync(request, Token);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        await using var archive = new ZipArchive(await answer.Content.ReadAsStreamAsync(Token));
        var entry = Assert.Single(archive.Entries);
        var path = Path.Combine(directory, entry.Name);
        await entry.ExtractToFileAsync(path, overwrite: true, Token);
        return path;
    }

    private async Task<JsonElement> SendAsync(HttpMethod method, string route, HttpContent? content, HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route);
        request.Content = content;
        using var answer = await client.SendAsync(request, Token);
        var text = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.StatusCode == expected, route + ": " + answer.StatusCode + " " + text);
        return JsonDocument.Parse(text).RootElement;
    }

    /// <summary>The examples file the command line writes for the team space of the host, with the techniques of the screen.</summary>
    private async Task<string> ByTheCommandLineAsync(string contract, string name)
    {
        var output = Path.Combine(directory, name + Guid.NewGuid().ToString("N"));
        var run = await CliRun.Of(["generate", "--contract", contract, "--microcks-url", Microcks.GetHttpEndpoint().ToString(),
            "--team-space", SharedInfrastructure.Simulation("team-spaces/payments-team"), "--output-directory", output, .. Techniques.SelectMany(technique => new[] { "--technique", technique })]);
        Assert.True(run.ExitCode == 0, run.Described);
        return await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(output, "*", SearchOption.AllDirectories)), Token);
    }

    /// <summary>What the mock answers to this body, sent as any client of GraphQL does.</summary>
    private async Task<JsonNode> AskAsync(JsonNode body)
    {
        using var client = new HttpClient();
        using var sent = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var answer = await client.PostAsync(new Uri(Microcks.GetHttpEndpoint(), "/graphql/films-graph-examples/1.0.0"), sent, Token);
        var text = await answer.Content.ReadAsStringAsync(Token);
        Assert.True(answer.StatusCode == HttpStatusCode.OK, body.ToJsonString() + ": " + answer.StatusCode + " " + text);
        return JsonNode.Parse(text)!;
    }

    private sealed record DeliveredExample(string Operation, string Name, JsonNode Request, JsonNode Response);

    private static async Task<List<DeliveredExample>> ExamplesOfAsync(string file)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(await File.ReadAllTextAsync(file, Token)));
        return [.. ((YamlMappingNode)stream.Documents[0].RootNode["operations"]).Children.SelectMany(operation => ((YamlMappingNode)operation.Value).Children.Select(example =>
        {
            var request = Json(example.Value["request"]["body"]);
            var verb = request["query"]!.GetValue<string>().StartsWith("mutation", StringComparison.Ordinal) ? "MUTATION " : "QUERY ";
            return new DeliveredExample(verb + operation.Key, example.Key.ToString(), request, Json(example.Value["response"]["body"]));
        }))];
    }

    private static JsonNode Json(YamlNode node) => node switch
    {
        YamlMappingNode members => new JsonObject(members.Children.Select(member => KeyValuePair.Create(member.Key.ToString(), Value(member.Value)))),
        YamlSequenceNode elements => new JsonArray([.. elements.Children.Select(Value)]),
        _ => Value(node)!,
    };

    private static JsonNode? Value(YamlNode node) => node switch
    {
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain, Value: "null" or "true" or "false" } literal => JsonNode.Parse(literal.Value),
        YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain } plain when double.TryParse(plain.Value, System.Globalization.CultureInfo.InvariantCulture, out _) => JsonNode.Parse(plain.Value!),
        YamlScalarNode text => JsonValue.Create(text.Value),
        _ => Json(node),
    };
}
