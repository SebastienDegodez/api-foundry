using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Foundry.Application.ClientGeneration;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.IntegrationTest.Cli;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The git repository of the SDK of acme-payments and the runs of its CI (EP-007), whatever its forge: a bare repository whose default branch holds the pull
/// request of the initialisation, merged; each run in a clone of its own, with the command line of this build and the pinned Kiota. What a forge does with
/// the file of its pipeline is for the class of each forge.
/// </summary>
internal abstract partial class SdkRepositoryRuns
{
    public const string Branch = "foundry/regenerate-sdk-dotnet";
    public const string Generated = "src/AcmePayments.Client/Generated";
    public const string Custom = "src/AcmePayments.Client/Custom";
    private const string Identity = "-c user.name=Lucas -c user.email=lucas@acme.example";
    private static readonly TimeSpan Bound = TimeSpan.FromMinutes(10);
    private static readonly Uri Mocks = new("http://microcks.acme.example:8080");
    private static int lastPort = 20000 + (Environment.ProcessId % 10000);

    private protected const string Install = "Install the foundry command line";

    private protected readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-sdk-regeneration-");
    private readonly List<string> held = [];

    /// <summary>The project of the SDK, in its language.</summary>
    public SdkProject Project { get; private protected init; } = SdkProject.Of(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp));

    private int clones;

    private protected int Clones => clones;

    private protected string Origin => Path.Combine(folder.FullName, "origin.git");

    private protected static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>acme-payments 2.3.0 of this folder of references, without refunds.list.</summary>
    public static async Task<string> Contract230Async() =>
        RefundsList().Replace(await ReferenceAsync("acme-payments-2.3.0.yaml"), string.Empty, 1);

    /// <summary>acme-payments 2.4.0, which adds refunds.list.</summary>
    public static async Task<string> Contract240Async() => (await ReferenceAsync("acme-payments-2.3.0.yaml")).Replace("version: \"2.3.0\"", "version: \"2.4.0\"", StringComparison.Ordinal);

    /// <summary>acme-payments 2.5.0, whose refunds.create takes a refundReference.</summary>
    public static async Task<string> Contract250Async() => (await ReferenceAsync("acme-payments-2.4.0.yaml")).Replace("version: \"2.4.0\"", "version: \"2.5.0\"", StringComparison.Ordinal);

    /// <summary>acme-payments 3.0.0, whose refund names its identifier id, refundId before.</summary>
    public static async Task<string> Contract300Async() => (await Contract240Async())
        .Replace("version: \"2.4.0\"", "version: \"3.0.0\"", StringComparison.Ordinal)
        .Replace("required: [refundId, status]", "required: [id, status]", StringComparison.Ordinal)
        .Replace("        refundId:\n          type: string\n        status:", "        id:\n          type: string\n        status:", StringComparison.Ordinal)
        .Replace("refundId: rf_7Hk2Qa", "id: rf_7Hk2Qa", StringComparison.Ordinal);

    /// <summary>What the team pushes on this branch of the SDK repository.</summary>
    public async Task PushedAsync(string branch, string message, Action<string> change)
    {
        var clone = await CloneAsync();
        await GitAsync(clone, $"checkout --quiet {branch}");
        change(clone);
        await GitAsync(clone, "add --all");
        await GitAsync(clone, $"{Identity} commit --quiet --message \"{message}\"");
        await GitAsync(clone, $"push --quiet origin {branch}");
    }

    /// <summary>The command line answers this from now on, whatever it is asked, and tells this on its error output.</summary>
    public Task CommandLineAnswersAsync(string json, string told = "") =>
        WriteToolAsync("foundry", "#!/bin/sh\ncat >&2 <<'TOLD'\n" + told + "\nTOLD\ncat <<'JSON'\n" + json + "\nJSON\n");

    /// <summary>The steps after which the folder of the job held this file, which only the branch of the pull request has.</summary>
    public IReadOnlyList<string> Held => held;

    /// <summary>The last step run: the one that failed, when one did.</summary>
    public string? LastStep { get; private protected set; }

    /// <summary>A file by which <see cref="Held"/> knows the branch of the pull request.</summary>
    public const string Mark = "only-on-the-branch.txt";

    /// <summary>The files a branch changes since it left the default one.</summary>
    public async Task<IReadOnlyList<string>> ChangedAsync(string branch) =>
        (await GitAsync(Origin, $"diff --name-only main...{branch}")).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The text of a file on a branch.</summary>
    public Task<string> TextAsync(string branch, string path) => GitAsync(Origin, $"show {branch}:{path}");

    public Task<string> HeadAsync(string branch) => GitAsync(Origin, $"rev-parse {branch}");

    /// <summary>The number of commits a branch holds since it left the default one.</summary>
    public async Task<int> CommitsAsync(string branch) => int.Parse((await GitAsync(Origin, $"rev-list --count main..{branch}")).Trim(), CultureInfo.InvariantCulture);

    public async Task<bool> HoldsAsync(string branch) => (await GitAsync(Origin, $"branch --list {branch}")).Trim().Length > 0;

    [GeneratedRegex("    get:\n      operationId: refunds\\.list\n(?:      .*\n)+", RegexOptions.None, 1000)]
    private static partial Regex RefundsList();

    private static Task<string> ReferenceAsync(string file) => File.ReadAllTextAsync(Containers.SharedInfrastructure.Simulation("reference/kiota-client/" + file), Token);

    /// <summary>
    /// A free port no other test takes before the host listens on it: under 32768, where Linux starts to give ports by
    /// itself, and each one given once.
    /// </summary>
    private protected static int FreePort()
    {
        var port = Interlocked.Increment(ref lastPort);
        while (IsTaken(port))
        {
            port = Interlocked.Increment(ref lastPort);
        }
        return port;
    }

    private static bool IsTaken(int port)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port);
        try
        {
            listener.Start();
            return false;
        }
        catch (SocketException)
        {
            return true;
        }
    }

    /// <summary>The files of the pull request of the initialisation, as Foundry proposes them, merged on the default branch.</summary>
    private protected async Task InitialiseAsync(RepositoryName repository, Uri web)
    {
        var api = ApiIdentity.Of("acme-payments", "2.3.0");
        var contract = new SdkContract(api, new YamlMockServedContracts().PointedAt(await Contract230Async(), MockAddress.Of(Mocks, api)));
        var kiota = new PinnedKiota();
        var projects = new KiotaSdkProjects((plan, place, cancellation) => ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), place, cancellation), kiota);
        var files = (await projects.GeneratedAsync(Project, contract, Token)).And(projects.CreatedOnce(Project, contract, repository.Forge));
        var target = new SdkRepository(new SdkTarget(api.Name, Project.Language), repository);
        var proposed = new Proposed();
        await new ForgeSdkInitialisations(new Dictionary<Forge, ISdkRepositoryForge> { [repository.Forge] = proposed }, new FrenchPullRequests(), web)
            .OpenAsync(new SdkInitialisationId(Guid.NewGuid()), new SdkInitialisation(target, new SdkManifest(new SdkBuild(api, kiota.Generator().Version), files)), new TeamSpaceId("payments-team"), Token);

        await GitAsync(folder.FullName, $"init --quiet --bare --initial-branch=main {Origin}");
        var clone = await CloneAsync();
        foreach (var file in proposed.Files)
        {
            var place = Path.Combine(clone, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(place)!);
            await File.WriteAllTextAsync(place, file.Content, Token);
        }

        await GitAsync(clone, "checkout --quiet -B main");
        await GitAsync(clone, "add --all --force");
        await GitAsync(clone, $"{Identity} commit --quiet --message \"Initialiser le SDK\"");
        await GitAsync(clone, "push --quiet origin main");
        await WriteToolAsync("foundry", $"#!/bin/sh\nexec dotnet '{typeof(Foundry.Cli.FoundryCli).Assembly.Location}' \"$@\"\n");
    }

    /// <summary>A program of the PATH of the runs.</summary>
    private protected async Task WriteToolAsync(string name, string script)
    {
        var tool = Path.Combine(folder.CreateSubdirectory("tools").FullName, name);
        await File.WriteAllTextAsync(tool, script, Token);
        await ProcessRun.Of("chmod", ["+x", tool], folder.FullName, Bound, Token);
    }

    private protected async Task<string> CloneAsync()
    {
        var clone = Path.Combine(folder.FullName, "clone-" + Interlocked.Increment(ref clones).ToString(CultureInfo.InvariantCulture));
        await GitAsync(folder.FullName, $"clone --quiet {Origin} {clone}");
        return clone;
    }

    private protected static async Task<string> GitAsync(string directory, string arguments)
    {
        var run = await ProcessRun.Of("bash", ["-c", "git " + arguments], directory, Bound, Token);
        Assert.True(run.ExitCode == 0, arguments + "\n" + run.Output);
        return run.Output;
    }

    /// <summary>What a step left in the folder of the job: only the branch of the pull request holds the mark.</summary>
    private protected void Look(string clone, string step) => held.AddRange(File.Exists(Path.Combine(clone, Mark)) ? [step] : []);

    /// <summary>The description of a workflow or a pipeline of the clone.</summary>
    private protected static YamlMappingNode Described(string file)
    {
        var stream = new YamlStream();
        using var reader = new StreamReader(file);
        stream.Load(reader);
        return (YamlMappingNode)stream.Documents[0].RootNode;
    }

    private protected Task<ProcessRun> ShellAsync(string clone, string command, IReadOnlyList<string> variables)
    {
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host ? Path.GetDirectoryName(host) + ":" : string.Empty;
        return ToolRestores.RunAsync(command, () => ProcessRun.Of("env", [$"PATH={Path.Combine(folder.FullName, "tools")}:{dotnet}{Environment.GetEnvironmentVariable("PATH")}", "MSBUILDDISABLENODEREUSE=1", .. variables, "bash", "-e", "-c", command],
            clone, Bound, Token), Token);
    }

    private protected static string? Text(YamlMappingNode node, string name) => node.Children.TryGetValue(name, out var value) ? value.ToString() : null;

    /// <summary>The forge that receives the pull request of the initialisation.</summary>
    private sealed class Proposed : ISdkRepositoryForge
    {
        public IReadOnlyList<SdkFile> Files { get; private set; } = [];

        public Task<SdkRepositoryReading?> ReadAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) =>
            Task.FromResult<SdkRepositoryReading?>(null);

        public Task<SdkRegenerationReading?> RegenerationAsync(RepositoryName repository, string manifest, BranchName branch, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task OpenAsync(RepositoryName repository, SdkPullRequest pullRequest, CancellationToken cancellationToken)
        {
            Files = pullRequest.Files;
            return Task.CompletedTask;
        }
    }

    /// <summary>A team whose pull requests are in French; the initialisation reads nothing else of its settings.</summary>
    private sealed class FrenchPullRequests : ITeamSpaceSettings
    {
        public ValueTask<string> PullRequestLanguageOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult("fr");

        public ValueTask<GenerationSettings> GenerationAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<GenerationSettings?> GenerationIfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<AiChoice> AiChoiceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<DisabledAlgorithms> DisabledAlgorithmsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
