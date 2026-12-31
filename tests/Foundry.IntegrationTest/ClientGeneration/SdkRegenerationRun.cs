using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The SDK repository of acme-payments on a GitHub Enterprise Server a test holds, and the runs of its own workflow <c>regenerate.yml</c> (EP-007):
/// each step of the job read from the default branch and run by bash as GitHub Actions runs it, with a <c>gh</c> that keeps the pull requests and the workflows started in files, and the OIDC tokens of
/// <see cref="EnterpriseServer"/>; Foundry, a host on a real port that verifies them.
/// </summary>
internal sealed partial class SdkRegenerationRun : SdkRepositoryRuns, IAsyncDisposable
{
    private readonly EnterpriseServer forge;
    private readonly SdkContractHost foundry;
    private readonly string address;

    private SdkRegenerationRun(EnterpriseServer forge, SdkContractHost foundry, string address) => (this.forge, this.foundry, this.address) = (forge, foundry, address);

    private string State => Path.Combine(folder.FullName, "forge");

    /// <summary>The SDK repository initialised on acme-payments 2.3.0, which has no refunds.list yet.</summary>
    public static Task<SdkRegenerationRun> InitialisedAsync() => InitialisedAsync(ClientLanguage.CSharp);

    /// <summary>The same, in this language.</summary>
    public static async Task<SdkRegenerationRun> InitialisedAsync(ClientLanguage language)
    {
        var port = FreePorts.Next();
        var address = "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
        var forge = await EnterpriseServer.StartAsync(Token);
        var foundry = await new SdkContractHost(forge, address) { Language = language }.SeededAsync(Token);
        foundry.Listening(port);
        var run = new SdkRegenerationRun(forge, foundry, address) { Project = SdkProject.Of(new SdkTarget(new ApiName("acme-payments"), language)) };
        Directory.CreateDirectory(run.State);
        await run.InitialiseAsync(new RepositoryName(Forge.GitHub, EnterpriseServer.SdkRepository), new Uri(forge.Address));
        await run.WriteToolAsync("gh", await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "forge-gh.py"), Token));
        return run;
    }

    /// <summary>Foundry imports this contract, merged in the contract repository at this commit.</summary>
    public Task ImportedAsync(string version, string commit, string contract) =>
        foundry.ImportedAsync(version, commit, System.Text.Encoding.UTF8.GetBytes(contract), Token);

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

    /// <summary>The person closes the pull request without merging it.</summary>
    public void Close(int number)
    {
        var pulls = Kept("pulls.json");
        pulls[number - 1]!["state"] = "closed";
        File.WriteAllText(Path.Combine(State, "pulls.json"), pulls.ToJsonString());
    }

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

    [GeneratedRegex(@"\$\{\{\s*(?<expression>[^}]+?)\s*\}\}", RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture)]
    private static partial Regex Expression();

    private JsonArray Kept(string file) =>
        Path.Combine(State, file) is var place && File.Exists(place) ? JsonNode.Parse(File.ReadAllText(place))!.AsArray() : [];

    /// <summary>
    /// Each command of the job <c>regenerate</c>, in order, until one fails, its expressions answered as GitHub Actions answers
    /// them for this event; the installation of the command line left out, the one of this build being run.
    /// </summary>
    private async Task<ProcessRun> RunAsync(string trigger, Dictionary<string, string> payload)
    {
        var clone = await CloneAsync();
        var runner = folder.CreateSubdirectory("runner-" + Clones.ToString(CultureInfo.InvariantCulture)).FullName;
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
            Look(clone, step.Name!);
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

    /// <summary>The steps of a job of a workflow of the clone, each with the variables of the workflow, of the job and its own.</summary>
    private static IReadOnlyList<WorkflowStep> Steps(string clone, string workflow, string job)
    {
        var described = (YamlMappingNode)((YamlMappingNode)Described(Path.Combine(clone, ".github", "workflows", workflow)).Children["jobs"]).Children[job];
        return
        [
            .. ((YamlSequenceNode)described.Children["steps"]).Children.Cast<YamlMappingNode>().Select(step => new WorkflowStep(
                Text(step, "name"), Text(step, "id"), Text(step, "run"), Variables(described).Concat(Variables(step)).GroupBy(variable => variable.Key).ToDictionary(group => group.Key, group => group.Last().Value))),
        ];
    }

    private static IEnumerable<KeyValuePair<string, string>> Variables(YamlMappingNode node) =>
        node.Children.TryGetValue("env", out var variables)
            ? ((YamlMappingNode)variables).Children.Select(variable => KeyValuePair.Create(variable.Key.ToString(), variable.Value.ToString()))
            : [];

    private sealed record WorkflowStep(string? Name, string? Id, string? Command, IReadOnlyDictionary<string, string> Variables);
}
