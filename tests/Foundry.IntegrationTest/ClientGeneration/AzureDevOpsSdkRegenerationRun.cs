using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using Foundry.IntegrationTest.Forges;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The SDK repository of acme-payments on an Azure DevOps a test holds (<see cref="AzureDevOpsServer"/>), and the runs of its own pipeline
/// <c>azure-pipelines-regenerate.yml</c> (EP-007): each command of the job read from the default branch and run by bash as Azure Pipelines runs it, the
/// pull requests and the token of the run asked of that server; Foundry, a host on a real port that verifies the token.
/// </summary>
internal sealed partial class AzureDevOpsSdkRegenerationRun : SdkRepositoryRuns, IAsyncDisposable
{
    private readonly AzureDevOpsSdkHost foundry;
    private readonly string address;

    private AzureDevOpsSdkRegenerationRun(AzureDevOpsServer forge, AzureDevOpsSdkHost foundry, string address) => (Forge, this.foundry, this.address) = (forge, foundry, address);

    public AzureDevOpsServer Forge { get; }

    /// <summary>The SDK repository initialised on acme-payments 2.3.0, which has no refunds.list yet; the tokens of its runs signed by an issuer of this address.</summary>
    public static async Task<AzureDevOpsSdkRegenerationRun> InitialisedAsync(string state, string issuers)
    {
        var port = FreePorts.Next();
        var address = "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
        var forge = await AzureDevOpsServer.StartAsync(issuers, Token);
        forge.HoldTheRegeneration();
        var foundry = new AzureDevOpsSdkHost(forge, PersonalTokenHost.StorageIn(state, "file"), TimeProvider.System, publicAddress: address);
        foundry.Listening(port);
        var run = new AzureDevOpsSdkRegenerationRun(forge, await foundry.SeededAsync(), address);
        await run.InitialiseAsync(new RepositoryName(Domain.SharedKernel.Forge.AzureDevOps, AzureDevOpsServer.SdkRepository), new Uri(address));
        return run;
    }

    /// <summary>Foundry imports this contract, merged in the contract repository at this commit.</summary>
    public Task ImportedAsync(string version, string commit, string contract) => foundry.ImportedAsync(version, commit, System.Text.Encoding.UTF8.GetBytes(contract));

    /// <summary>The pipeline run by Foundry, with the repository and the commit of the contract, or by a person who types them.</summary>
    public Task<ProcessRun> StartedAsync(string commit, string repository = AzureDevOpsServer.ContractRepository) =>
        RunAsync("Manual", new Dictionary<string, string> { ["contractRepository"] = repository, ["contractCommit"] = commit });

    /// <summary>The pipeline run by its schedule.</summary>
    public Task<ProcessRun> ScheduledAsync() => RunAsync("Schedule", []);

    /// <summary>The pull requests of the SDK repository, in the order they were opened.</summary>
    public IReadOnlyList<JsonNode> PullRequests() => [.. Forge.PullRequests];

    /// <summary>The person abandons the pull request.</summary>
    public void Abandon(int number) => Forge.PullRequests.ElementAt(number - 1)["status"] = "abandoned";

    /// <summary>The person merges the pull request in one commit of the default branch, and leaves its branch as it is.</summary>
    public async Task SquashAsync(int number)
    {
        var pull = Forge.PullRequests.ElementAt(number - 1);
        await PushedAsync("main", pull["title"]!.GetValue<string>(), clone => GitAsync(clone, $"merge --quiet --squash origin/{Branch}").GetAwaiter().GetResult());
        pull["status"] = "completed";
        pull["lastMergeSourceCommit"] = new JsonObject { ["commitId"] = (await HeadAsync(Branch)).Trim() };
    }

    /// <summary>The build identity may push nothing any more, or may again.</summary>
    public async Task PushRefusedAsync(bool refused)
    {
        var hook = Path.Combine(Origin, "hooks", "pre-receive");
        await File.WriteAllTextAsync(hook, refused ? "#!/bin/sh\necho \"TF401027: You need the Git 'GenericContribute' permission ##vso[task.setvariable variable=x]y\" >&2\nexit 1\n" : "#!/bin/sh\nexit 0\n", Token);
        await ProcessRun.Of("chmod", ["+x", hook], Origin, TimeSpan.FromMinutes(1), Token);
    }

    public async ValueTask DisposeAsync()
    {
        await foundry.DisposeAsync();
        await Forge.DisposeAsync();
        folder.Delete(recursive: true);
    }

    [GeneratedRegex(@"\$\{\{\s*parameters\.(?<name>\w+)\s*\}\}", RegexOptions.NonBacktracking | RegexOptions.ExplicitCapture)]
    private static partial Regex Parameter();

    /// <summary>
    /// Each command of the job <c>regenerate</c>, in order, until one fails, its variables and parameters answered as Azure Pipelines answers them for this
    /// run; the installation of the command line left out, the one of this build being run.
    /// </summary>
    private async Task<ProcessRun> RunAsync(string reason, Dictionary<string, string> parameters)
    {
        var clone = await CloneAsync();
        var agent = folder.CreateSubdirectory("agent-" + Clones.ToString(CultureInfo.InvariantCulture)).FullName;
        var described = Described(Path.Combine(clone, "azure-pipelines-regenerate.yml"));
        foreach (var parameter in ((YamlSequenceNode)described.Children["parameters"]).Children.Cast<YamlMappingNode>())
        {
            parameters.TryAdd(Text(parameter, "name")!, Text(parameter, "default")!);
        }

        var job = Assert.Single(((YamlSequenceNode)described.Children["jobs"]).Children.Cast<YamlMappingNode>());
        var output = string.Empty;
        foreach (var step in ((YamlSequenceNode)job.Children["steps"]).Children.Cast<YamlMappingNode>().Where(step => step.Children.ContainsKey("bash") && Text(step, "displayName") != Install))
        {
            LastStep = Text(step, "displayName");
            var run = await ShellAsync(clone, Text(step, "bash")!,
            [
                .. Variables(described, "variables"), .. Variables(step, "env").Select(variable => Answered(variable, parameters)),
                "FOUNDRY_URL=" + address, "AGENT_TEMPDIRECTORY=" + agent, "BUILD_REASON=" + reason, "BUILD_SOURCEBRANCH=refs/heads/main", "BUILD_REPOSITORY_ID=" + AzureDevOpsServer.SdkId,
                "SYSTEM_COLLECTIONURI=" + Forge.Collection, "SYSTEM_TEAMPROJECT=payments", "SYSTEM_TEAMPROJECTID=d3c9e3f0-74e2-4c71-8c75-8f3e4b2a9c33", "SYSTEM_OIDCREQUESTURI=" + Forge.Collection + "oidctoken",
            ]);
            output += run.Output;
            Look(clone, LastStep!);
            if (run.ExitCode != 0)
            {
                return new ProcessRun(run.ExitCode, output);
            }
        }

        return new ProcessRun(0, output);
    }

    private static string Answered(string variable, Dictionary<string, string> parameters) =>
        Parameter().Replace(variable, found => parameters[found.Groups["name"].Value]).Replace("$(System.AccessToken)", AzureDevOpsServer.BuildToken, StringComparison.Ordinal);

    private static IEnumerable<string> Variables(YamlMappingNode node, string name) =>
        node.Children.TryGetValue(name, out var variables) ? ((YamlMappingNode)variables).Children.Select(variable => variable.Key + "=" + variable.Value) : [];
}
