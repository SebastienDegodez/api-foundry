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

/// <summary>
/// Once for the class, in a language: the Microcks of the proof, the client Kiota generated in that language, and its calls. Only
/// how the client is built and called is the language's own (<see cref="CallAsync"/>).
/// </summary>
public abstract class KiotaProof(ClientLanguage language) : IAsyncLifetime
{
    public const string Contract = "order-api-1.3";

    public const string Operation = "POST /orders";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("kiota-proof-");

    private MicrocksContainer? microcks;

    /// <summary>The build of the client and its calls, or what stopped them.</summary>
    internal ProcessRun Called { get; private set; } = new(-1, "not called");

    internal IReadOnlyList<ProofExample> Examples { get; private set; } = [];

    internal IReadOnlyList<ProofAnswer> Answers { get; private set; } = [];

    /// <summary>Where the program of the language reads the examples, in the repository.</summary>
    private protected virtual string ExamplesFile => "examples.json";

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

        // The options of `foundry client generate order-api-1.3 --lang <language>`: the contract aimed at the mock, the name derived.
        var name = ClientName.Of(new ApiName(Contract), language);
        var mock = microcks.GetRestMockEndpoint("Order API", "1.3");
        var contract = new YamlMockServedContracts().PointedAt(
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/order-api-1.3.yaml"), token),
            MockAddress.Of(new Uri(mock.GetLeftPart(UriPartial.Authority)), ApiIdentity.Of("Order API", "1.3")));
        await ClientGenerationModule.GenerateAsync(PlanOf(name, ApiIdentity.Of(Contract, "1.3"), contract), new KiotaOnPath(Environment.GetEnvironmentVariable("PATH")), repository.FullName, token);

        await WriteAsync(ExamplesFile, new JsonArray([.. Examples.Select(example =>
            (JsonNode)new JsonObject { ["name"] = example.Name, ["request"] = example.Request.DeepClone() })]).ToJsonString(), token);
        Called = await CallAsync(repository, name, token);
        Answers = Called.ExitCode == 0 ? AnswersOf(Called.Output) : [];
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        repository.Delete(recursive: true);
        if (microcks is not null)
        {
            await microcks.DisposeAsync();
        }
    }

    /// <summary>The plan <c>foundry client generate</c> makes for the client of this name, without a lock.</summary>
    internal static ApiClientPlanViewModel PlanOf(ClientName name, ApiIdentity api, string contract) =>
        new(api, contract, name.Language.Value, name.ClassName, name.Namespace, name.Folder, new PinnedKiota().Generator().Version.Value)
        { ContractFile = new ContractFile(name, api.Version).RepositoryPath };

    /// <summary>
    /// Builds a program over the client, then has it send the request of each example, read into the model Kiota generated: one line
    /// per example, its name, the status received, the answer written back by Kiota, and the type that carried it (the model, the
    /// exception generated for the status, or Kiota's ApiException for an undeclared one), separated by tabulations.
    /// </summary>
    private protected abstract Task<ProcessRun> CallAsync(DirectoryInfo checkout, ClientName name, CancellationToken token);

    /// <summary>Writes a file of the repository.</summary>
    private protected async Task WriteAsync(string path, string text, CancellationToken token)
    {
        var file = Path.Combine(repository.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, text, token);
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
            ["language"] = language.Value,
            ["version"] = new PinnedKiota().Generator().Version.Value,
            ["provedAt"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            ["contract"] = Contract,
            ["examples"] = Examples.Count,
        }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }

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
