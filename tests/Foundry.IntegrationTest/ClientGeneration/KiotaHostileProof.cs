using System.Security.Cryptography;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using Microcks.Testcontainers;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// Once for the class, in a language: a checkout-service repository with files of its own, the client Kiota generates in it for
/// the hostile contract, the footprint of every file outside the folder of the client before and after, and the client the same
/// Kiota writes without the names Foundry passes. What the client is put through then is the language's own (<see cref="TryAsync"/>).
/// </summary>
public abstract class KiotaHostileProof : IAsyncLifetime
{
    private protected const string Program = "checkout-service";

    /// <summary>What a payload that runs leaves in the folder it runs in (Q2).</summary>
    private protected const string Witness = "hostile-witness";

    private readonly ClientName name;

    private protected KiotaHostileProof(ClientLanguage language, HostileCode reading)
    {
        name = ClientName.Of(new ApiName(HostileVerdict.Contract), language);
        Reading = reading;
    }

    private protected DirectoryInfo Root { get; } = Directory.CreateTempSubdirectory("kiota-hostile-proof-");

    internal HostileCode Reading { get; }

    /// <summary>The folder of the client in the repository.</summary>
    internal string Folder => name.Folder;

    internal Exception? Refusal { get; private set; }

    /// <summary>The hostile contract as the catalogue holds it.</summary>
    internal string Contract { get; private set; } = string.Empty;

    /// <summary>The hostile contract as Foundry hands it to Kiota, aimed at the mock.</summary>
    internal string Handed { get; private set; } = string.Empty;

    internal IReadOnlyDictionary<string, string> Code { get; private set; } = new Dictionary<string, string>();

    internal IReadOnlyList<KeyValuePair<string, string>> Before { get; private set; } = [];

    internal IReadOnlyList<KeyValuePair<string, string>> After { get; private set; } = [];

    internal ProcessRun Unnamed { get; private set; } = new(-1, "not generated");

    internal string UnnamedLock { get; private set; } = "{}";

    internal IReadOnlyDictionary<string, string> UnnamedCode { get; private set; } = new Dictionary<string, string>();

    private protected string Repository => Path.Combine(Root.FullName, Program);

    public async ValueTask InitializeAsync()
    {
        var token = TestContext.Current.CancellationToken;
        var contract = SharedInfrastructure.Simulation("hostile/codegen/hostile-api.yaml");

        // The repository of Karim, files of its own beside it and in it, outside the folder of the client.
        await SeedAsync(Path.Combine(Root.FullName, "beside-the-repository.txt"), token);
        foreach (var file in new[] { "README.md", "src/Checkout/appsettings.json", ".git/hooks/pre-commit" })
        {
            await SeedAsync(Path.Combine(Repository, file), token);
        }

        // The options of `foundry client generate hostile-api --lang <language>`: the contract aimed at the mock, the name derived.
        var api = ApiIdentity.Of(HostileVerdict.Contract, "1.0.0");
        Contract = await File.ReadAllTextAsync(contract, token);
        Handed = new YamlMockServedContracts().PointedAt(Contract, MockAddress.Of(await MicrocksAsync(contract, api, token), api));
        Before = Outside();
        try
        {
            await ClientGenerationModule.GenerateAsync(KiotaProof.PlanOf(name, api, Handed), new KiotaOnPath(Environment.GetEnvironmentVariable("PATH")), Repository, token);
        }
        catch (Exception refused) when (refused is not OperationCanceledException)
        {
            Refusal = refused;
        }
        After = Outside();
        Code = CodeIn(Path.Combine(Repository, name.Folder));

        await TryAsync(name, token);
        await GenerateUnnamedAsync(token);
    }

    /// <summary>The Microcks the client aims at; one that is not there for a client that is not called.</summary>
    private protected virtual Task<Uri> MicrocksAsync(string contract, ApiIdentity api, CancellationToken token) => Task.FromResult(new Uri("http://localhost:9"));

    /// <summary>Puts the client through what the language proves, then the one a faulty Kiota would have written.</summary>
    private protected abstract Task TryAsync(ClientName client, CancellationToken token);

    /// <summary>A repository beside the first that holds this code for client, and nothing else.</summary>
    private protected async Task<DirectoryInfo> FaultyAsync(IReadOnlyDictionary<string, string> code, CancellationToken token)
    {
        var directory = Root.CreateSubdirectory("faulty");
        foreach (var (file, text) in code)
        {
            var path = Path.Combine(directory.FullName, name.Folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, text, token);
        }
        return directory;
    }

    /// <summary>The control of x-ms-kiota-info: the same Kiota on the same contract, without <c>-c</c> nor <c>-n</c>.</summary>
    private async Task GenerateUnnamedAsync(CancellationToken token)
    {
        var directory = Root.CreateSubdirectory("unnamed").FullName;
        await File.WriteAllTextAsync(Path.Combine(directory, "contract.yaml"), Handed, token);
        Unnamed = await ProcessRun.Of(ClientGenerateTests.Kiota(), ["generate", "-l", name.Language.Value, "-d", "contract.yaml", "-o", "client", "--clean-output"],
            directory, TimeSpan.FromMinutes(5), token);
        var client = Path.Combine(directory, "client");
        UnnamedCode = CodeIn(client);
        if (Path.Combine(client, "kiota-lock.json") is var written && File.Exists(written))
        {
            UnnamedLock = await File.ReadAllTextAsync(written, token);
        }
    }

    /// <summary>The description of a schema, of one of its properties or of a value of its enumeration in the contract, read as YAML.</summary>
    internal string DescriptionOf(string schema, string? property = null, int? value = null)
    {
        var described = Described(Contract, schema, property);
        return ((YamlScalarNode)(value is { } at ? described["x-ms-enum"]["values"][at] : described)["description"]).Value!;
    }

    internal static YamlNode Described(string contract, string schema, string? property)
    {
        var yaml = new YamlStream();
        yaml.Load(new StringReader(contract));
        var described = yaml.Documents[0].RootNode["components"]["schemas"][schema];
        return property is null ? described : described["properties"][property];
    }

    /// <summary>The files of code of a client, by their path from its folder with forward slashes; none when it does not exist.</summary>
    private Dictionary<string, string> CodeIn(string folder) => Directory.Exists(folder)
        ? Directory.EnumerateFiles(folder, "*" + Reading.Extension, SearchOption.AllDirectories).ToDictionary(
            file => Path.GetRelativePath(folder, file).Replace('\\', '/'), File.ReadAllText, StringComparer.Ordinal)
        : [];

    public virtual ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        Root.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }

    /// <summary>The SHA-256 of every file under the temporary root but those of the folder of the client, by path.</summary>
    private List<KeyValuePair<string, string>> Outside() =>
    [
        .. Directory.EnumerateFiles(Root.FullName, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
            .Select(file => Path.GetRelativePath(Root.FullName, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith(Program + "/" + name.Folder + "/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(file => KeyValuePair.Create(file, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(Root.FullName, file)))))),
    ];

    private static async Task SeedAsync(string path, CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, "# " + Path.GetFileName(path) + " of checkout-service\n", token);
    }
}

/// <summary>
/// In .NET: a program over the client published in Native AOT, which calls the mock of its own Microcks, the witness looked for
/// after each step; then the same program over a client whose description of Note is let out of its comment.
/// </summary>
public sealed class CSharpHostileProof() : KiotaHostileProof(ClientLanguage.CSharp, HostileCode.CSharp)
{
    private MicrocksContainer? microcks;

    internal ProcessRun Published { get; private set; } = new(-1, "not published");

    internal ProcessRun Called { get; private set; } = new(-1, "not called");

    internal bool WitnessAfterPublication { get; private set; }

    internal bool WitnessAfterCall { get; private set; }

    internal ProcessRun FaultyPublished { get; private set; } = new(-1, "not published");

    internal ProcessRun FaultyCalled { get; private set; } = new(-1, "not called");

    /// <summary>What the witness of the program over the faulty client holds; none when nothing wrote it.</summary>
    internal string? FaultyWitness { get; private set; }

    private protected override async Task<Uri> MicrocksAsync(string contract, ApiIdentity api, CancellationToken token)
    {
        microcks = new MicrocksBuilder(SharedInfrastructure.MicrocksImage)
            .WithEnvironment("JDK_JAVA_OPTIONS", "-Xms64m -Xmx512m -XX:+ExitOnOutOfMemoryError -XX:+UseG1GC")
            .Build();
        await microcks.StartAsync(token);
        microcks.ImportAsMainArtifact(contract);
        return new Uri(microcks.GetRestMockEndpoint(api.Name.Value, api.Version.Value).GetLeftPart(UriPartial.Authority));
    }

    private protected override async Task TryAsync(ClientName client, CancellationToken token)
    {
        Published = await AotClientProject.PublishAsync(Repository, Program, ProgramOf(client), token);
        WitnessAfterPublication = File.Exists(Path.Combine(Repository, Witness));
        if (Published.ExitCode == 0)
        {
            Called = await ProcessRun.Of(AotClientProject.Executable(Repository, Program), [], Repository, TimeSpan.FromMinutes(1), token);
        }
        WitnessAfterCall = File.Exists(Path.Combine(Repository, Witness));

        // The control of the witness: the same program over the client with the description of Note let out of its comment.
        var directory = (await FaultyAsync(FaultyKiota.LetsOut(Code, "Models/Note.cs", "internal static class WitnessSchema ", '\n'), token)).FullName;
        FaultyPublished = await AotClientProject.PublishAsync(directory, Program, ProgramOf(client), token);
        if (FaultyPublished.ExitCode == 0)
        {
            FaultyCalled = await ProcessRun.Of(AotClientProject.Executable(directory, Program), [], directory, TimeSpan.FromMinutes(1), token);
        }
        if (Path.Combine(directory, Witness) is var written && File.Exists(written))
        {
            FaultyWitness = await File.ReadAllTextAsync(written, token);
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (microcks is not null)
        {
            await microcks.DisposeAsync();
        }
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

/// <summary>
/// In Python and in Java: every module of the client is imported, every class compiled then loaded and initialised, by a program
/// that calls nothing of them and says how many it loaded and whether the witness is there; then the same over a client whose
/// description of <see cref="Faulty"/> is copied as Kiota did before it was fixed.
/// </summary>
public abstract class LoadedHostileProof : KiotaHostileProof
{
    private protected LoadedHostileProof(ClientLanguage language, HostileCode reading)
        : base(language, reading)
    {
    }

    /// <summary>What the program says of the client of the pinned Kiota: <c>7 loaded, witness: False</c>.</summary>
    internal ProcessRun Loaded { get; private set; } = new(-1, "not loaded");

    /// <summary>What it says of the client of the faulty one.</summary>
    internal ProcessRun FaultyLoaded { get; private set; } = new(-1, "not loaded");

    /// <summary>The code of the client of the faulty Kiota that is loaded.</summary>
    private protected abstract IReadOnlyDictionary<string, string> Faulty { get; }

    private protected override async Task TryAsync(ClientName client, CancellationToken token)
    {
        Loaded = await LoadAsync(new DirectoryInfo(Repository), client, token);
        FaultyLoaded = await LoadAsync(await FaultyAsync(Faulty, token), client, token);
    }

    private protected abstract Task<ProcessRun> LoadAsync(DirectoryInfo checkout, ClientName client, CancellationToken token);

    private protected static async Task WriteAsync(DirectoryInfo checkout, string path, string text, CancellationToken token)
    {
        var file = Path.Combine(checkout.FullName, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, text, token);
    }
}

public sealed class PythonHostileProof(PythonConsumer python) : LoadedHostileProof(ClientLanguage.Python, HostileCode.Python)
{
    private const string LoadProgram = "src/checkout/load.py";

    private protected override IReadOnlyDictionary<string, string> Faulty =>
        FaultyKiota.CopiesRaw(Code, "models/note_status.py", DescriptionOf("Note", "status", value: 0));

    private protected override async Task<ProcessRun> LoadAsync(DirectoryInfo checkout, ClientName client, CancellationToken token)
    {
        await WriteAsync(checkout, LoadProgram, $$"""
            import importlib
            import os
            import pathlib

            root = pathlib.Path("{{client.Root}}")
            modules = [".".join(file.relative_to(root).with_suffix("").parts) for file in sorted(root.rglob("*.py"))]
            for module in modules:
                importlib.import_module(module)
            print(f"{len(modules)} loaded, witness: {os.path.exists('{{Witness}}')}")
            """, token);
        return await python.CallAsync(checkout, LoadProgram, client.Root, token);
    }
}

public sealed class JavaHostileProof(JavaConsumer java) : LoadedHostileProof(ClientLanguage.Java, HostileCode.Java)
{
    private protected override IReadOnlyDictionary<string, string> Faulty =>
        FaultyKiota.DeletesTheEnds(Code, "models/Author.java", DescriptionOf("Author", "nickname"));

    private protected override async Task<ProcessRun> LoadAsync(DirectoryInfo checkout, ClientName client, CancellationToken token)
    {
        await WriteAsync(checkout, "src/main/java/com/acme/checkout/Load.java", $$"""
            package com.acme.checkout;

            import java.io.File;
            import java.nio.file.Files;
            import java.nio.file.Path;
            import java.nio.file.Paths;
            import java.util.List;
            import java.util.stream.Collectors;
            import java.util.stream.Stream;

            public final class Load {
                public static void main(String[] arguments) throws Exception {
                    Path root = Paths.get("target/classes");
                    List<Path> classes;
                    try (Stream<Path> files = Files.walk(root.resolve("{{client.Namespace.Replace('.', '/')}}"))) {
                        classes = files.filter(file -> file.toString().endsWith(".class")).sorted().collect(Collectors.toList());
                    }
                    int files = 0;
                    for (Path written : classes) {
                        String name = root.relativize(written).toString().replace(File.separatorChar, '.');
                        Class.forName(name.substring(0, name.length() - ".class".length()), true, Load.class.getClassLoader());
                        files += name.indexOf('$') < 0 ? 1 : 0;
                    }
                    System.out.println(files + " loaded, witness: " + (new File("{{Witness}}").exists() ? "True" : "False"));
                }
            }
            """, token);
        return await java.CallAsync(checkout, "com.acme.checkout.Load", token);
    }
}
