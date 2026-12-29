using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Cli;
using Foundry.IntegrationTest.Containers;
using YamlDotNet.RepresentationModel;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// An SDK repository in a temporary folder (EP-007), removed after: the files of the pull request of its initialisation, the
/// code written by the pinned Kiota of the PATH, and the steps of its own CI, run by bash as GitHub Actions, or Azure Pipelines, runs
/// them.
/// </summary>
internal sealed class SdkRepositoryFolder(Forge forge, ClientLanguage? language = null) : IDisposable
{
    private const string Commit = "git add --all --force && git -c user.name=Lucas -c user.email=lucas@acme.example commit --quiet --no-verify --message change";

    private static readonly TimeSpan Bound = TimeSpan.FromMinutes(15);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-sdk-repository-");

    private readonly PythonOfTheCi python = new();

    public void Dispose()
    {
        folder.Delete(recursive: true);
        python.Dispose();
    }

    /// <summary>The place in the folder of this file of the repository.</summary>
    public string Place(string path) => Path.Combine(folder.FullName, path);

    /// <summary>The files of the pull request of the initialisation of this contract of the references, written in the folder.</summary>
    public async Task<SdkFiles> InitialisedAsync(string api, string version, string contract, CancellationToken token) =>
        await InitialisedAsync(new SdkContract(ApiIdentity.Of(api, version),
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/kiota-client/" + contract), token)), token);

    /// <summary>The files of the pull request of the initialisation of this contract, written in the folder.</summary>
    public async Task<SdkFiles> InitialisedAsync(SdkContract contract, CancellationToken token)
    {
        var project = SdkProject.Of(new SdkTarget(contract.Api.Name, language ?? ClientLanguage.CSharp));
        var projects = new KiotaSdkProjects((plan, repository, cancellation) => ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), repository, cancellation),
            new PinnedKiota());
        var files = (await projects.GeneratedAsync(project, contract, token)).And(projects.CreatedOnce(project, contract, forge));
        foreach (var file in files.All)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Place(file.Path))!);
            await File.WriteAllTextAsync(Place(file.Path), file.Content, token);
        }

        return files;
    }

    /// <summary>The steps of this job of the CI that run a command, in order, each with the variables of the job and its own.</summary>
    public IReadOnlyList<CiStep> Steps(SdkFiles files, string job)
    {
        var (path, command) = forge == Forge.AzureDevOps ? ("azure-pipelines.yml", "bash") : (".github/workflows/ci.yml", "run");
        var workflow = new YamlStream();
        workflow.Load(new StringReader(Assert.Single(files.All, file => file.Path == path).Content));
        var described = Job(((YamlMappingNode)workflow.Documents[0].RootNode).Children["jobs"], job);
        return
        [
            .. ((YamlSequenceNode)described.Children["steps"]).Children.Cast<YamlMappingNode>()
                .Where(step => step.Children.ContainsKey(command))
                .Select(step => new CiStep(step.Children[command].ToString().Trim(), [.. Variables(described), .. Variables(step)])),
        ];
    }

    /// <summary>GitHub Actions names its jobs by a key, Azure Pipelines lists them.</summary>
    private static YamlMappingNode Job(YamlNode jobs, string name) => jobs is YamlSequenceNode listed
        ? Assert.Single(listed.Children.Cast<YamlMappingNode>(), job => job.Children["job"].ToString() == name)
        : (YamlMappingNode)Assert.Single(((YamlMappingNode)jobs).Children, job => job.Key.ToString() == name).Value;

    /// <summary>
    /// This job, which checks the generated code, on the commit of a pull request that makes this change on the repository of
    /// acme-payments 2.3.0, and what only the index of git can hold (<paramref name="staged"/>); every step but the last succeeds.
    /// </summary>
    public async Task<ProcessRun> CheckedAsync(string job, Func<Task> change, string? staged, CancellationToken token) =>
        await CheckedAsync(await InitialisedAsync("acme-payments", "2.3.0", "acme-payments-2.3.0.yaml", token), job, change, staged, token);

    /// <summary>The same, for the repository of these files.</summary>
    public async Task<ProcessRun> CheckedAsync(SdkFiles files, string job, Func<Task> change, string? staged, CancellationToken token)
    {
        var steps = Steps(files, job);
        await SucceededAsync(new CiStep("git init --quiet && " + Commit, []), token);
        await change();
        // Checked out again, as the CI does: with the line endings the repository asks for.
        var commit = staged is null ? Commit : Commit.Replace(" && ", " && " + staged + " && ", StringComparison.Ordinal);
        await SucceededAsync(new CiStep(commit + " && git rm -r --quiet --cached . && git reset --quiet --hard", []), token);
        foreach (var step in steps.Take(steps.Count - 1))
        {
            await SucceededAsync(step, token);
        }

        return await RunAsync(steps[^1], token);
    }

    private async Task SucceededAsync(CiStep step, CancellationToken token)
    {
        var run = await RunAsync(step, token);
        Assert.True(run.ExitCode == 0, run.Output);
    }

    /// <summary>A command of the CI, run by bash in the folder with the dotnet of these tests, no MSBuild node left behind.</summary>
    public Task<ProcessRun> RunAsync(string command, CancellationToken token) => RunAsync(new CiStep(command, []), token);

    /// <summary>A step of the CI, run by bash in the folder with its variables and the dotnet of these tests.</summary>
    public async Task<ProcessRun> RunAsync(CiStep step, CancellationToken token)
    {
        var interpreter = language == ClientLanguage.Python ? await python.PathAsync(token) : string.Empty;
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host ? Path.GetDirectoryName(host) + ":" : string.Empty;
        return await ToolRestores.RunAsync(step.Command, () => ProcessRun.Of("env", [$"PATH={interpreter}{dotnet}{Environment.GetEnvironmentVariable("PATH")}", "MSBUILDDISABLENODEREUSE=1", .. step.Variables, "bash", "-e", "-c", step.Command],
            folder.FullName, Bound, token), token);
    }

    private static IEnumerable<string> Variables(YamlMappingNode node) =>
        node.Children.TryGetValue("env", out var variables)
            ? ((YamlMappingNode)variables).Children.Select(variable => variable.Key + "=" + variable.Value)
            : [];
}

/// <summary>A step of a CI that runs a command: the command, and its variables as <c>NAME=value</c>.</summary>
internal sealed record CiStep(string Command, IReadOnlyList<string> Variables);
