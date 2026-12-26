using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.ClientGeneration;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Forges;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Forges;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The SDK repository of acme-payments on a forge a test holds, and the runs of its own workflow <c>regenerate.yml</c> (EP-007):
/// a bare git repository whose default branch holds the pull request of the initialisation, merged; each step of the job read
/// from that branch and run by bash as GitHub Actions runs it, in a clone of its own, with the command line of this build, the
/// pinned Kiota, a <c>gh</c> that keeps the pull requests and the workflows started in files, and the OIDC tokens of
/// <see cref="EnterpriseServer"/>; Foundry, a host on a real port that verifies them.
/// </summary>
internal sealed partial class SdkRegenerationRun : IAsyncDisposable
{
    public const string Branch = "foundry/regenerate-sdk-dotnet";
    public const string Generated = "src/AcmePayments.Client/Generated";
    public const string Custom = "src/AcmePayments.Client/Custom";
    private const string Install = "Install the foundry command line";
    private const string Identity = "-c user.name=Lucas -c user.email=lucas@acme.example";
    private static readonly TimeSpan Bound = TimeSpan.FromMinutes(10);
    private static readonly Uri Mocks = new("http://microcks.acme.example:8080");

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-sdk-regeneration-");
    private readonly EnterpriseServer forge;
    private readonly SdkContractHost foundry;
    private readonly string address;
    private readonly List<string> held = [];
    private int clones;

    private SdkRegenerationRun(EnterpriseServer forge, SdkContractHost foundry, string address) => (this.forge, this.foundry, this.address) = (forge, foundry, address);

    private string Origin => Path.Combine(folder.FullName, "origin.git");

    private string State => Path.Combine(folder.FullName, "forge");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The SDK repository initialised on acme-payments 2.3.0, which has no refunds.list yet.</summary>
    public static async Task<SdkRegenerationRun> InitialisedAsync()
    {
        var port = FreePort();
        var address = "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
        var forge = await EnterpriseServer.StartAsync(Token);
        var foundry = await new SdkContractHost(forge, address).SeededAsync(Token);
        foundry.Listening(port);
        var run = new SdkRegenerationRun(forge, foundry, address);
        await run.InitialiseAsync();
        return run;
    }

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

    /// <summary>Foundry imports this contract, merged in the contract repository at this commit.</summary>
    public Task ImportedAsync(string version, string commit, string contract) =>
        foundry.ImportedAsync(version, commit, System.Text.Encoding.UTF8.GetBytes(contract), Token);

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

    /// <summary>The workflow run by the trigger of Foundry, with the repository and the commit of the contract.</summary>
    public Task<ProcessRun> TriggeredAsync(string version, string commit, string repository = EnterpriseServer.ContractRepository) =>
        RunAsync("repository_dispatch", new Dictionary<string, string>
        {
            ["github.event.client_payload.version"] = version,
            ["github.event.client_payload.repository"] = repository,
            ["github.event.client_payload.commit"] = commit,
        });

    /// <summary>The workflow run by its schedule.</summary>
    public Task<ProcessRun> ScheduledAsync() => RunAsync("schedule", []);

    /// <summary>The pull requests of the SDK repository, in the order they were opened.</summary>
    public IReadOnlyList<JsonNode> PullRequests() => [.. Kept("pulls.json").Select(pull => pull!)];

    /// <summary>The workflows started on a branch, as <c>ci.yml foundry/regenerate-sdk-dotnet</c>.</summary>
    public IReadOnlyList<string> Started() => [.. Kept("started.json").Select(started => started!.GetValue<string>())];

    /// <summary>The next call of the workflow to the forge with this method and this end of path fails, once: « PATCH /pulls ».</summary>
    public void Interrupt(string call) => File.WriteAllText(Path.Combine(State, "interrupted"), call);

    /// <summary>The command line answers this from now on, whatever it is asked.</summary>
    public Task CommandLineAnswersAsync(string json) =>
        File.WriteAllTextAsync(Path.Combine(folder.FullName, "tools", "foundry"), "#!/bin/sh\ncat <<'JSON'\n" + json + "\nJSON\n", Token);

    /// <summary>The steps after which the folder of the job held this file, which only the branch of the pull request has.</summary>
    public IReadOnlyList<string> Held => held;

    /// <summary>The last step run: the one that failed, when one did.</summary>
    public string? LastStep { get; private set; }

    /// <summary>A file by which <see cref="Held"/> knows the branch of the pull request.</summary>
    public const string Mark = "only-on-the-branch.txt";

    /// <summary>The person closes the pull request without merging it.</summary>
    public void Close(int number)
    {
        var pulls = Kept("pulls.json");
        pulls[number - 1]!["state"] = "closed";
        File.WriteAllText(Path.Combine(State, "pulls.json"), pulls.ToJsonString());
    }

    /// <summary>The files a branch changes since it left the default one.</summary>
    public async Task<IReadOnlyList<string>> ChangedAsync(string branch) =>
        (await GitAsync(Origin, $"diff --name-only main...{branch}")).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The text of a file on a branch.</summary>
    public Task<string> TextAsync(string branch, string path) => GitAsync(Origin, $"show {branch}:{path}");

    public Task<string> HeadAsync(string branch) => GitAsync(Origin, $"rev-parse {branch}");

    /// <summary>The number of commits a branch holds since it left the default one.</summary>
    public async Task<int> CommitsAsync(string branch) => int.Parse((await GitAsync(Origin, $"rev-list --count main..{branch}")).Trim(), CultureInfo.InvariantCulture);

    public async Task<bool> HoldsAsync(string branch) => (await GitAsync(Origin, $"branch --list {branch}")).Trim().Length > 0;

    /// <summary>The commands of this job of the CI of the repository, run on this branch until one fails.</summary>
    public async Task<ProcessRun> CheckedAsync(string branch, string job)
    {
        var clone = await CloneAsync();
        await GitAsync(clone, $"checkout --quiet {branch}");
        var run = new ProcessRun(0, string.Empty);
        foreach (var step in Steps(clone, "ci.yml", job).Where(step => step.Command is not null).TakeWhile(_ => run.ExitCode == 0))
        {
            run = await ShellAsync(clone, step.Command!, [.. step.Variables.Select(variable => variable.Key + "=" + variable.Value)]);
        }

        return run;
    }

    public async ValueTask DisposeAsync()
    {
        await foundry.DisposeAsync();
        await forge.DisposeAsync();
        folder.Delete(recursive: true);
    }

    [GeneratedRegex("    get:\n      operationId: refunds\\.list\n(?:      .*\n)+", RegexOptions.None, 1000)]
    private static partial Regex RefundsList();

    [GeneratedRegex(@"\$\{\{\s*(?<expression>[^}]+?)\s*\}\}", RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture)]
    private static partial Regex Expression();

    private static Task<string> ReferenceAsync(string file) => File.ReadAllTextAsync(Containers.SharedInfrastructure.Simulation("reference/kiota-client/" + file), Token);

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private JsonArray Kept(string file) =>
        Path.Combine(State, file) is var place && File.Exists(place) ? JsonNode.Parse(File.ReadAllText(place))!.AsArray() : [];

    /// <summary>The files of the pull request of the initialisation, as Foundry proposes them, merged on the default branch.</summary>
    private async Task InitialiseAsync()
    {
        var api = ApiIdentity.Of("acme-payments", "2.3.0");
        var contract = new SdkContract(api, new YamlMockServedContracts().PointedAt(await Contract230Async(), MockAddress.Of(Mocks, api)));
        var project = SdkProject.Of(api.Name);
        var kiota = new PinnedKiota();
        var projects = new KiotaSdkProjects((plan, repository, cancellation) => ClientGenerationModule.GenerateAsync(plan, new KiotaOnPath(Environment.GetEnvironmentVariable("PATH")), repository, cancellation), kiota);
        var files = (await projects.GeneratedAsync(project, contract, Token)).And(projects.CreatedOnce(project, contract, Forge.GitHub));
        var target = new SdkRepository(new SdkTarget(api.Name, ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, EnterpriseServer.SdkRepository));
        var proposed = new Proposed();
        await new ForgeSdkInitialisations(new Dictionary<Forge, ISdkRepositoryForge> { [Forge.GitHub] = proposed }, new FrenchPullRequests(), new Uri(forge.Address))
            .OpenAsync(new SdkInitialisationId(Guid.NewGuid()), new SdkInitialisation(target, new SdkManifest(new SdkBuild(api, kiota.Generator().Version), files)), new TeamSpaceId("payments-team"), Token);

        Directory.CreateDirectory(State);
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
        await WriteToolsAsync();
    }

    /// <summary>The <c>gh</c> and the <c>foundry</c> of the PATH of the runs.</summary>
    private async Task WriteToolsAsync()
    {
        var tools = folder.CreateSubdirectory("tools").FullName;
        await File.WriteAllTextAsync(Path.Combine(tools, "gh"), await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "forge-gh.py"), Token), Token);
        await File.WriteAllTextAsync(Path.Combine(tools, "foundry"), $"#!/bin/sh\nexec dotnet '{typeof(Foundry.Cli.FoundryCli).Assembly.Location}' \"$@\"\n", Token);
        await ProcessRun.Of("chmod", ["+x", Path.Combine(tools, "gh"), Path.Combine(tools, "foundry")], tools, Bound, Token);
    }

    private async Task<string> CloneAsync()
    {
        var clone = Path.Combine(folder.FullName, "clone-" + Interlocked.Increment(ref clones).ToString(CultureInfo.InvariantCulture));
        await GitAsync(folder.FullName, $"clone --quiet {Origin} {clone}");
        return clone;
    }

    private static async Task<string> GitAsync(string directory, string arguments)
    {
        var run = await ProcessRun.Of("bash", ["-c", "git " + arguments], directory, Bound, Token);
        Assert.True(run.ExitCode == 0, arguments + "\n" + run.Output);
        return run.Output;
    }

    /// <summary>
    /// Each command of the job <c>regenerate</c>, in order, until one fails, its expressions answered as GitHub Actions answers
    /// them for this event; the installation of the command line left out, the one of this build being run.
    /// </summary>
    private async Task<ProcessRun> RunAsync(string trigger, Dictionary<string, string> payload)
    {
        var clone = await CloneAsync();
        var runner = folder.CreateSubdirectory("runner-" + clones.ToString(CultureInfo.InvariantCulture)).FullName;
        var known = new Dictionary<string, string>(payload)
        {
            ["github.event_name"] = trigger,
            ["github.token"] = "ci-token",
            ["vars.FOUNDRY_URL"] = address,
        };
        var (code, output) = (0, string.Empty);
        foreach (var step in Steps(clone, "regenerate.yml", "regenerate").Where(step => step.Command is not null && step.Name != Install))
        {
            LastStep = step.Name;
            var outputs = Path.Combine(runner, "output");
            await File.WriteAllTextAsync(outputs, string.Empty, Token);
            var run = await ShellAsync(clone, step.Command!,
            [
                .. step.Variables.Select(variable => variable.Key + "=" + Answered(variable.Value, known)),
                "GITHUB_OUTPUT=" + outputs, "RUNNER_TEMP=" + runner, "GITHUB_EVENT_NAME=" + trigger, "GITHUB_REPOSITORY=" + EnterpriseServer.SdkRepository,
                "GITHUB_REPOSITORY_OWNER=payments-team", "ACTIONS_ID_TOKEN_REQUEST_URL=" + forge.Address + "/ci/token?api-version=2.0", "ACTIONS_ID_TOKEN_REQUEST_TOKEN=ci-request-token",
                "FORGE_STATE=" + State,
            ]);
            (code, output) = (run.ExitCode, output + run.Output);
            held.AddRange(File.Exists(Path.Combine(clone, Mark)) ? [step.Name!] : []);
            foreach (var line in (await File.ReadAllLinesAsync(outputs, Token)).Where(line => step.Id is not null))
            {
                known[$"steps.{step.Id}.outputs.{line[..line.IndexOf('=', StringComparison.Ordinal)]}"] = line[(line.IndexOf('=', StringComparison.Ordinal) + 1)..];
            }

            if (code != 0)
            {
                break;
            }
        }

        return new ProcessRun(code, output);
    }

    /// <summary>The value of a variable of the workflow: an alternative of an expression is the first known and not empty; none is empty.</summary>
    private static string Answered(string value, Dictionary<string, string> known) => Expression().Replace(value, found =>
        found.Groups["expression"].Value.Split("||", StringSplitOptions.TrimEntries)
            .Select(term => term.StartsWith('\'') ? term.Trim('\'') : known.GetValueOrDefault(term, string.Empty))
            .FirstOrDefault(answer => answer.Length > 0, string.Empty));

    private Task<ProcessRun> ShellAsync(string clone, string command, IReadOnlyList<string> variables)
    {
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host ? Path.GetDirectoryName(host) + ":" : string.Empty;
        return ToolRestores.RunAsync(command, () => ProcessRun.Of("env", [$"PATH={Path.Combine(folder.FullName, "tools")}:{dotnet}{Environment.GetEnvironmentVariable("PATH")}", "MSBUILDDISABLENODEREUSE=1", .. variables, "bash", "-e", "-c", command],
            clone, Bound, Token), Token);
    }

    /// <summary>The steps of a job of a workflow of the clone, each with the variables of the workflow, of the job and its own.</summary>
    private static IReadOnlyList<WorkflowStep> Steps(string clone, string workflow, string job)
    {
        var stream = new YamlStream();
        using var reader = new StreamReader(Path.Combine(clone, ".github", "workflows", workflow));
        stream.Load(reader);
        var described = (YamlMappingNode)((YamlMappingNode)((YamlMappingNode)stream.Documents[0].RootNode).Children["jobs"]).Children[job];
        return
        [
            .. ((YamlSequenceNode)described.Children["steps"]).Children.Cast<YamlMappingNode>().Select(step => new WorkflowStep(
                Text(step, "name"), Text(step, "id"), Text(step, "run"), Variables(described).Concat(Variables(step)).GroupBy(variable => variable.Key).ToDictionary(group => group.Key, group => group.Last().Value))),
        ];
    }

    private static string? Text(YamlMappingNode node, string name) => node.Children.TryGetValue(name, out var value) ? value.ToString() : null;

    private static IEnumerable<KeyValuePair<string, string>> Variables(YamlMappingNode node) =>
        node.Children.TryGetValue("env", out var variables)
            ? ((YamlMappingNode)variables).Children.Select(variable => KeyValuePair.Create(variable.Key.ToString(), variable.Value.ToString()))
            : [];

    private sealed record WorkflowStep(string? Name, string? Id, string? Command, IReadOnlyDictionary<string, string> Variables);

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
