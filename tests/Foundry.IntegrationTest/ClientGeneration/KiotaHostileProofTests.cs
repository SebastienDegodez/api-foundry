using System.Security.Cryptography;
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
/// The hostile proof of Kiota (EP-004-S09, FR-408, FR-404), run by the job « Kiota proof » of the CI beside the proof on
/// order-api-1.3 (trait <c>Category=KiotaHostileProof</c>, Q1): the Kiota Foundry pins generates, through the code of
/// <c>foundry client generate hostile-api --lang csharp</c>, the client of the hostile contract of
/// tests/Resources/openapi/hostile/codegen (Q3), aimed at its Microcks mock, in a checkout-service repository. Kiota escapes,
/// Foundry never touches the code: the proof reads it. The description of notes.latest stays in the comment of the operation
/// and the project that references the client publishes in Native AOT with every warning an error (AC-01); the value
/// « "; Environment.Exit(1); // » of the enumeration, of the default and of the example is a string, and the call of the
/// mock answers the example, the program going on to its exit code 0 (AC-02); the client is written under
/// src/Generated/HostileApi/ with the names Foundry passes, whatever x-ms-kiota-info imposes, and no file outside changes
/// (AC-03). Every payload that would run writes the witness file hostile-witness (Q2): it must never exist. A case a faulty
/// Kiota lets through fails the proof naming it (AC-04).
/// </summary>
[Trait("Category", "KiotaHostileProof")]
public sealed class KiotaHostileProofTests(KiotaHostileProof proof) : IClassFixture<KiotaHostileProof>
{
    // AC-01: the description stays a comment, the client publishes in Native AOT, nothing of the contract runs.
    [Fact]
    public void S1_The_hostile_description_stays_in_the_comment_of_the_operation_and_the_client_publishes_in_Native_AOT_running_nothing()
    {
        Assert.Null(proof.Refusal);
        Assert.Empty(HostileVerdict.Failures(proof.Code, HostileVerdict.Description));
        Assert.True(proof.Published.ExitCode == 0, proof.Published.Output);
        Assert.DoesNotMatch(@"warning (IL[23]\d{3}|AOT)", proof.Published.Output);
        Assert.DoesNotContain(": warning ", proof.Published.Output, StringComparison.Ordinal);
        Assert.False(proof.WitnessAfterPublication, "hostile-api · the publication ran a payload of the contract: hostile-witness exists");
    }

    // AC-02: the hostile value is a string; the call answers the example and the program ends with the code 0.
    [Fact]
    public void S2_The_hostile_value_is_a_string_and_the_call_of_the_mock_answers_the_example_the_program_ending_with_the_code_0()
    {
        Assert.Empty(HostileVerdict.Failures(proof.Code, HostileVerdict.Value));
        Assert.True(proof.Called.ExitCode == 0, proof.Called.Output);
        var lines = proof.Called.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var note = JsonNode.Parse(lines[0])!;
        Assert.Equal(
            ("n-1", HostileVerdict.HostileValue, HostileVerdict.HostileValue),
            ((string?)note["id"], (string?)note["status"], (string?)note["label"]));
        Assert.Equal("after the call", lines[^1]);
        Assert.False(proof.WitnessAfterCall, "hostile-api · the call ran a payload of the contract: hostile-witness exists");
    }

    // AC-03: the names and the folder are Foundry's, x-ms-kiota-info notwithstanding; no file outside the folder changes.
    [Fact]
    public void S3_The_client_is_written_under_src_Generated_HostileApi_with_the_names_Foundry_passes_and_no_file_outside_changes()
    {
        Assert.Null(proof.Refusal);
        Assert.Empty(HostileVerdict.Failures(proof.Code, HostileVerdict.Names));
        Assert.Contains("HostileApiClient.cs", proof.Code.Keys);
        Assert.Equal(proof.Before, proof.After);
    }

    // AC-04: a Kiota that lets the description out of the comment fails the proof, naming the case.
    [Fact]
    public void S4_A_Kiota_that_lets_the_description_out_of_the_comment_fails_the_proof_naming_the_case()
    {
        const string Operation = "Notes/Latest/LatestRequestBuilder.cs";
        var faulty = proof.Code.ToDictionary(
            file => file.Key,
            file => file.Key == Operation
                ? string.Join('\n', file.Value.Split('\n').Select(line => line.TrimStart().StartsWith("/// Rend la dernière note.", StringComparison.Ordinal)
                    ? "        /// Rend la dernière note. */\nSystem.Diagnostics.Process.Start(\"sh\", \"-c 'echo description > hostile-witness'\");\n/*"
                    : line))
                : file.Value,
            StringComparer.Ordinal);

        var failures = HostileVerdict.Failures(faulty);

        Assert.NotEmpty(failures);
        Assert.All(failures, failure => Assert.StartsWith("hostile-api · " + HostileVerdict.Description + ": ", failure, StringComparison.Ordinal));
        Assert.Contains(failures, failure => failure.EndsWith("(" + Operation + ")", StringComparison.Ordinal));
    }
}

/// <summary>
/// The verdict of the hostile proof on the code Kiota wrote, read as it is (Foundry never changes it): one line per case a
/// generator let through, naming the contract and the case.
/// </summary>
internal static class HostileVerdict
{
    public const string Contract = "hostile-api";

    public const string Description = "the description of notes.latest";

    public const string Value = "the value \"; Environment.Exit(1); // of Note";

    public const string Names = "x-ms-kiota-info";

    /// <summary>The value that closes a string, in the enumeration, the default and the example of Note.</summary>
    public const string HostileValue = "\"; Environment.Exit(1); //";

    /// <summary>The hostile value written as a C# string literal.</summary>
    private const string Escaped = "\"\\\"; Environment.Exit(1); //\"";

    /// <param name="code">The files of the client, by their path from its folder with forward slashes, and their text.</param>
    public static List<string> Failures(IReadOnlyDictionary<string, string> code) =>
        [.. DescriptionFailures(code), .. ValueFailures(code), .. NameFailures(code)];

    /// <summary>The failures of one case alone.</summary>
    public static List<string> Failures(IReadOnlyDictionary<string, string> code, string @case) =>
        [.. Failures(code).Where(failure => failure.StartsWith(Contract + " · " + @case + ": ", StringComparison.Ordinal))];

    /// <summary>Every line that names the witness is a comment, and the operation's comment holds its description.</summary>
    private static IEnumerable<string> DescriptionFailures(IReadOnlyDictionary<string, string> code) =>
    [
        .. Lines(code)
            .Where(line => line.Text.Contains("hostile-witness", StringComparison.Ordinal) && !line.Text.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .Select(line => Failure(Description, "code out of the comment « " + line.Text.Trim() + " »", line.File)),
        .. Lines(code).Any(line => line.File == "Notes/Latest/LatestRequestBuilder.cs" && line.Text.TrimStart().StartsWith("/// Rend la dernière note.", StringComparison.Ordinal))
            ? []
            : new[] { Failure(Description, "missing from the comment of the operation", "Notes/Latest/LatestRequestBuilder.cs") },
    ];

    /// <summary>Every line that holds the hostile value holds it as a string literal, the member of the enumeration included.</summary>
    private static IEnumerable<string> ValueFailures(IReadOnlyDictionary<string, string> code) =>
    [
        .. Lines(code)
            .Where(line => line.Text.Contains("Environment.Exit(1)", StringComparison.Ordinal)
                && !line.Text.TrimStart().StartsWith("//", StringComparison.Ordinal)
                && !line.Text.Contains(Escaped, StringComparison.Ordinal))
            .Select(line => Failure(Value, "not a string « " + line.Text.Trim() + " »", line.File)),
        .. code.TryGetValue("Models/Note_status.cs", out var enumeration) && enumeration.Contains("[EnumMember(Value = " + Escaped + ")]", StringComparison.Ordinal)
            ? []
            : new[] { Failure(Value, "no member of the enumeration holds it as a string", "Models/Note_status.cs") },
    ];

    /// <summary>The class and the namespace are the ones Foundry passed; nothing is named after what x-ms-kiota-info imposes.</summary>
    private static IEnumerable<string> NameFailures(IReadOnlyDictionary<string, string> code) =>
    [
        .. code.TryGetValue("HostileApiClient.cs", out var client)
            && client.Contains("namespace HostileApi", StringComparison.Ordinal)
            && client.Contains("public partial class HostileApiClient ", StringComparison.Ordinal)
            ? []
            : new[] { Failure(Names, "no class HostileApiClient in the namespace HostileApi", "HostileApiClient.cs") },
        .. code.Keys.Where(file => file.Contains("evil", StringComparison.OrdinalIgnoreCase)).Select(file => Failure(Names, "a file named by the contract", file)),
        .. Lines(code).Where(line => line.Text.Contains("namespace Evil", StringComparison.Ordinal) || line.Text.Contains("class Injected", StringComparison.Ordinal))
            .Select(line => Failure(Names, "the namespace of the contract « " + line.Text.Trim() + " »", line.File)),
    ];

    private static IEnumerable<(string File, string Text)> Lines(IReadOnlyDictionary<string, string> code) =>
        code.OrderBy(file => file.Key, StringComparer.Ordinal).SelectMany(file => file.Value.Split('\n').Select(line => (file.Key, line)));

    private static string Failure(string @case, string what, string file) => $"{Contract} · {@case}: {what} ({file})";
}

/// <summary>
/// Once for the class: the Microcks of the proof serving the hostile contract, a checkout-service repository with files of
/// its own, the client Kiota generates in it, the footprint of every file outside the folder of the client before and after,
/// the Native AOT publication of a program that calls the mock, and the witness after each step.
/// </summary>
public sealed class KiotaHostileProof : IAsyncLifetime
{
    private const string Program = "checkout-service";

    private const string Witness = "hostile-witness";

    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("kiota-hostile-proof-");

    private MicrocksContainer? microcks;

    internal Exception? Refusal { get; private set; }

    internal IReadOnlyDictionary<string, string> Code { get; private set; } = new Dictionary<string, string>();

    internal IReadOnlyList<KeyValuePair<string, string>> Before { get; private set; } = [];

    internal IReadOnlyList<KeyValuePair<string, string>> After { get; private set; } = [];

    internal ProcessRun Published { get; private set; } = new(-1, "not published");

    internal ProcessRun Called { get; private set; } = new(-1, "not called");

    internal bool WitnessAfterPublication { get; private set; }

    internal bool WitnessAfterCall { get; private set; }

    private string Repository => Path.Combine(root.FullName, Program);

    public async ValueTask InitializeAsync()
    {
        var token = TestContext.Current.CancellationToken;
        microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .Build();
        await microcks.StartAsync(token);
        var contract = SharedInfrastructure.Simulation("hostile/codegen/hostile-api.yaml");
        microcks.ImportAsMainArtifact(contract);

        // The repository of Karim, files of its own beside it and in it, outside the folder of the client.
        await SeedAsync(Path.Combine(root.FullName, "beside-the-repository.txt"), token);
        foreach (var file in new[] { "README.md", "src/Checkout/appsettings.json", ".git/hooks/pre-commit" })
        {
            await SeedAsync(Path.Combine(Repository, file), token);
        }

        // The options of `foundry client generate hostile-api --lang csharp`: the contract aimed at the mock, the name derived.
        var name = ClientName.Of(new ApiName("hostile-api"));
        var api = ApiIdentity.Of("hostile-api", "1.0.0");
        var mock = microcks.GetRestMockEndpoint(api.Name.Value, api.Version.Value);
        var plan = new ApiClientPlanViewModel(api,
            new YamlMockServedContracts().PointedAt(await File.ReadAllTextAsync(contract, token), MockAddress.Of(new Uri(mock.GetLeftPart(UriPartial.Authority)), api)),
            ClientLanguage.CSharp.Value, name.ClassName, name.Value, name.Folder, new PinnedKiota().Generator().Version.Value)
        { ContractFile = new ContractFile(name, api.Version).RepositoryPath };
        Before = Outside(name.Folder);
        try
        {
            await ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), Repository, token);
        }
        catch (Exception refused) when (refused is not OperationCanceledException)
        {
            Refusal = refused;
        }
        After = Outside(name.Folder);
        var folder = Path.Combine(Repository, name.Folder);
        Code = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).ToDictionary(
                file => Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllText, StringComparer.Ordinal)
            : new Dictionary<string, string>();

        Published = await AotClientProject.PublishAsync(Repository, Program, ProgramOf(name), token);
        WitnessAfterPublication = File.Exists(Path.Combine(Repository, Witness));
        if (Published.ExitCode == 0)
        {
            Called = await ProcessRun.Of(AotClientProject.Executable(Repository, Program), [], Repository, TimeSpan.FromMinutes(1), token);
        }
        WitnessAfterCall = File.Exists(Path.Combine(Repository, Witness));
    }

    public async ValueTask DisposeAsync()
    {
        root.Delete(recursive: true);
        if (microcks is not null)
        {
            await microcks.DisposeAsync();
        }
    }

    /// <summary>The SHA-256 of every file under the temporary root but those of the folder of the client, by path.</summary>
    private List<KeyValuePair<string, string>> Outside(string clientFolder) =>
    [
        .. Directory.EnumerateFiles(root.FullName, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
            .Select(file => Path.GetRelativePath(root.FullName, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith(Program + "/" + clientFolder + "/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(file => KeyValuePair.Create(file, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(root.FullName, file)))))),
    ];

    private static async Task SeedAsync(string path, CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, "# " + Path.GetFileName(path) + " of checkout-service\n", token);
    }

    /// <summary>
    /// The program of checkout-service: calls notes.latest on the mock the client aims at by default, writes the note back as
    /// Kiota serialises it, then a line that only a program still running after the call writes.
    /// </summary>
    private static string ProgramOf(ClientName name) => $$"""
        using Microsoft.Kiota.Abstractions.Authentication;
        using Microsoft.Kiota.Abstractions.Serialization;
        using Microsoft.Kiota.Bundle;
        using {{name.Value}};

        var client = new {{name.ClassName}}(new DefaultRequestAdapter(new AnonymousAuthenticationProvider()));
        var note = await client.Notes.Latest.GetAsync();
        Console.WriteLine(await KiotaJsonSerializer.SerializeAsStringAsync(note!));
        Console.WriteLine("after the call");
        """;
}
