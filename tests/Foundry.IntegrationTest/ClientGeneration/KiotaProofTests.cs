using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using Microcks.Testcontainers;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The proof of Kiota (EP-004-S03, FR-404), the job « Kiota proof » of the CI: the Kiota Foundry pins generates, with the
/// options of <c>foundry client generate</c>, the complete .NET client of the one reference contract order-api-1.3, aimed at
/// its Microcks mock; a small project referencing it publishes in Native AOT without warning and calls the mock with each of
/// the 12 verified examples of tests/Resources/reference/kiota-proof, each answer received as the example says, every error
/// in the exception Kiota generated for its status (AC-01). A changed answer fails the proof naming the contract, the
/// operation and the example (AC-02). On success, with <c>KIOTA_PROOF_RECORD</c> set, the proof writes its record there,
/// which the job keeps on the branch memory for the image to embed (Q3). Its own Microcks: the shared one serves other
/// examples of Order API 1.3. Run apart from the other tests (trait <c>Category=KiotaProof</c>).
/// </summary>
[Trait("Category", "KiotaProof")]
public sealed class KiotaProofTests(KiotaProof proof) : IClassFixture<KiotaProof>
{
    [Fact]
    public void The_pinned_Kiota_calls_the_12_verified_examples_of_order_api_1_3_on_its_mock_each_answer_as_the_example_says()
    {
        Assert.True(proof.Published.ExitCode == 0, proof.Published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", proof.Published.Output);
        Assert.DoesNotContain(": warning ", proof.Published.Output, StringComparison.Ordinal);

        var failures = ProofVerdict.Failures(KiotaProof.Contract, KiotaProof.Operation, proof.Examples, proof.Answers);

        Assert.Equal(12, proof.Examples.Count);
        Assert.Empty(failures);
        Assert.Contains(proof.Answers, answer => answer.Example == "email-mal-forme" && answer.Exception == "Problem");
        proof.Record();
    }

    [Fact]
    public void A_changed_answer_fails_the_proof_naming_the_contract_the_operation_and_the_example()
    {
        var altered = proof.Examples.Select(example => example.Name == "email-mal-forme"
            ? example with { Body = JsonNode.Parse("""{"title": "Invalid order", "status": 400}""")! }
            : example).ToList();

        var failures = ProofVerdict.Failures(KiotaProof.Contract, KiotaProof.Operation, altered, proof.Answers);

        var failure = Assert.Single(failures);
        Assert.StartsWith("order-api-1.3 · POST /orders · email-mal-forme: expected 400 ", failure, StringComparison.Ordinal);
    }
}

/// <summary>A verified example: its name, its request body, the status and the body of its answer.</summary>
internal sealed record ProofExample(string Name, JsonNode Request, int Status, JsonNode Body);

/// <summary>What the generated client received for an example: the status, the body it read and the type Kiota gave it.</summary>
internal sealed record ProofAnswer(string Example, int Status, JsonNode? Body, string Exception);

/// <summary>The verdict of the proof: one line per example not answered as it says, naming the contract, the operation and the example.</summary>
internal static class ProofVerdict
{
    public static List<string> Failures(string contract, string operation, IEnumerable<ProofExample> examples, IReadOnlyList<ProofAnswer> answers) =>
    [
        .. examples
            .Select(example => (example, answer: answers.FirstOrDefault(answer => answer.Example == example.Name)))
            .Where(pair => pair.answer is null || pair.answer.Status != pair.example.Status || !JsonNode.DeepEquals(pair.answer.Body, pair.example.Body))
            .Select(pair => $"{contract} · {operation} · {pair.example.Name}: expected {pair.example.Status} {pair.example.Body.ToJsonString()}, "
                + (pair.answer is null ? "no answer" : $"received {pair.answer.Status} {pair.answer.Body?.ToJsonString()} ({pair.answer.Exception})")),
    ];
}

/// <summary>Once for the class: the Microcks of the proof, the client Kiota generated, its Native AOT publication and its calls.</summary>
public sealed class KiotaProof : IAsyncLifetime
{
    public const string Contract = "order-api-1.3";

    public const string Operation = "POST /orders";

    private const string Program = "order-proof";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("kiota-proof-");

    private MicrocksContainer? microcks;

    internal ProcessRun Published { get; private set; } = new(-1, "not published");

    internal IReadOnlyList<ProofExample> Examples { get; private set; } = [];

    internal IReadOnlyList<ProofAnswer> Answers { get; private set; } = [];

    public async ValueTask InitializeAsync()
    {
        var token = TestContext.Current.CancellationToken;
        microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .Build();
        await microcks.StartAsync(token);
        microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"));
        microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/kiota-proof/order-api-1.3.examples.yaml"));
        microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/kiota-proof/order-api-1.3.metadata.yaml"));
        Examples = ExamplesOf(SharedInfrastructure.Simulation("reference/kiota-proof/order-api-1.3.examples.yaml"));

        // The options of `foundry client generate order-api-1.3 --lang csharp`: the contract aimed at the mock, the name derived.
        var name = ClientName.Of(new ApiName(Contract));
        var mock = microcks.GetRestMockEndpoint("Order API", "1.3");
        var contract = new YamlMockServedContracts().PointedAt(
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"), token),
            MockAddress.Of(new Uri(mock.GetLeftPart(UriPartial.Authority)), ApiIdentity.Of("Order API", "1.3")));
        var plan = new ApiClientPlanViewModel(ApiIdentity.Of(Contract, "1.3"), contract, ClientLanguage.CSharp.Value, name.ClassName, name.Value, name.Folder,
            new PinnedKiota().Generator().Version.Value)
        { ContractFile = new ContractFile(name, new ApiVersion("1.3")).RepositoryPath };
        await ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), repository.FullName, token);

        await File.WriteAllTextAsync(Path.Combine(repository.FullName, "examples.json"), new JsonArray([.. Examples.Select(example =>
            (JsonNode)new JsonObject { ["name"] = example.Name, ["request"] = example.Request.DeepClone() })]).ToJsonString(), token);
        Published = await AotClientProject.PublishAsync(repository.FullName, Program, ProgramOf(name), token);
        if (Published.ExitCode == 0)
        {
            var called = await ProcessRun.Of(AotClientProject.Executable(repository.FullName, Program), ["examples.json"], repository.FullName, TimeSpan.FromMinutes(2), token);
            Answers = AnswersOf(called.Output);
        }
    }

    public async ValueTask DisposeAsync()
    {
        repository.Delete(recursive: true);
        if (microcks is not null)
        {
            await microcks.DisposeAsync();
        }
    }

    /// <summary>With <c>KIOTA_PROOF_RECORD</c> set, writes the record of this successful proof there (EP-004-S03 Q3).</summary>
    internal void Record()
    {
        var path = Environment.GetEnvironmentVariable("KIOTA_PROOF_RECORD");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, new JsonObject
        {
            ["generator"] = ReadClientGeneratorUseCase.Generator,
            ["version"] = new PinnedKiota().Generator().Version.Value,
            ["provedAt"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            ["contract"] = Contract,
            ["examples"] = Examples.Count,
        }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }

    /// <summary>
    /// The program of the proof: for each example of the file given, its request read into the model Kiota generated, sent by
    /// the generated client; one line per example: its name, the status received, the answer written back by Kiota, and the
    /// type that carried it (the model, the exception generated for the status, or Kiota's ApiException for an undeclared one).
    /// </summary>
    private static string ProgramOf(ClientName name) => $$"""
        using System.Text.Json.Nodes;
        using Microsoft.Kiota.Abstractions;
        using Microsoft.Kiota.Abstractions.Authentication;
        using Microsoft.Kiota.Abstractions.Serialization;
        using Microsoft.Kiota.Bundle;
        using Microsoft.Kiota.Http.HttpClientLibrary;
        using {{name.Value}};
        using {{name.Value}}.Models;

        var status = new StatusRecorder();
        var handlers = KiotaClientFactory.CreateDefaultHandlers();
        handlers.Add(status);
        var client = new {{name.ClassName}}(new DefaultRequestAdapter(new AnonymousAuthenticationProvider(), httpClient: KiotaClientFactory.Create(handlers)));
        foreach (var example in JsonNode.Parse(File.ReadAllText(args[0]))!.AsArray())
        {
            var request = await KiotaJsonSerializer.DeserializeAsync(example!["request"]!.ToJsonString(), OrderRequest.CreateFromDiscriminatorValue);
            string answer;
            try
            {
                var order = await client.Orders.PostAsync(request!);
                answer = $"{status.Status}\t{await KiotaJsonSerializer.SerializeAsStringAsync(order!)}\tOrder";
            }
            catch (Problem problem)
            {
                answer = $"{problem.ResponseStatusCode}\t{await KiotaJsonSerializer.SerializeAsStringAsync(problem)}\tProblem";
            }
            catch (ApiException undeclared)
            {
                answer = $"{undeclared.ResponseStatusCode}\tnull\tApiException";
            }
            Console.WriteLine($"{(string)example["name"]!}\t{answer}");
        }

        internal sealed class StatusRecorder : DelegatingHandler
        {
            public int Status { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var response = await base.SendAsync(request, cancellationToken);
                Status = (int)response.StatusCode;
                return response;
            }
        }
        """;

    private static List<ProofAnswer> AnswersOf(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('\t'))
            .Where(fields => fields.Length == 4)
            .Select(fields => new ProofAnswer(fields[0], int.Parse(fields[1], CultureInfo.InvariantCulture), JsonNode.Parse(fields[2]), fields[3].Trim())),
    ];

    /// <summary>The examples of the APIExamples file of the proof, their bodies as JSON.</summary>
    private static List<ProofExample> ExamplesOf(string path)
    {
        var yaml = new YamlDotNet.RepresentationModel.YamlStream();
        yaml.Load(new StringReader(File.ReadAllText(path)));
        var operations = (YamlDotNet.RepresentationModel.YamlMappingNode)((YamlDotNet.RepresentationModel.YamlMappingNode)yaml.Documents[0].RootNode)["operations"];
        var examples = (YamlDotNet.RepresentationModel.YamlMappingNode)operations[Operation];
        return
        [
            .. examples.Children.Select(pair =>
            {
                var example = (YamlDotNet.RepresentationModel.YamlMappingNode)pair.Value;
                var response = (YamlDotNet.RepresentationModel.YamlMappingNode)example["response"];
                return new ProofExample(
                    ((YamlDotNet.RepresentationModel.YamlScalarNode)pair.Key).Value!,
                    Json(((YamlDotNet.RepresentationModel.YamlMappingNode)example["request"])["body"])!,
                    int.Parse(((YamlDotNet.RepresentationModel.YamlScalarNode)response["status"]).Value!, CultureInfo.InvariantCulture),
                    Json(response["body"])!);
            }),
        ];
    }

    /// <summary>A YAML node as JSON: a plain scalar that reads as an integer is a number, any other scalar a string.</summary>
    private static JsonNode? Json(YamlDotNet.RepresentationModel.YamlNode node) => node switch
    {
        YamlDotNet.RepresentationModel.YamlMappingNode mapping => new JsonObject(mapping.Children.Select(pair =>
            KeyValuePair.Create(((YamlDotNet.RepresentationModel.YamlScalarNode)pair.Key).Value!, Json(pair.Value)))),
        YamlDotNet.RepresentationModel.YamlSequenceNode sequence => new JsonArray([.. sequence.Children.Select(Json)]),
        YamlDotNet.RepresentationModel.YamlScalarNode { Style: YamlDotNet.Core.ScalarStyle.Plain } scalar when int.TryParse(scalar.Value, CultureInfo.InvariantCulture, out var number) => JsonValue.Create(number),
        YamlDotNet.RepresentationModel.YamlScalarNode scalar => JsonValue.Create(scalar.Value),
        _ => null,
    };
}
