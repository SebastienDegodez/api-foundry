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
/// code written by the pinned Kiota of the PATH, and the steps of its own CI, run by bash as GitHub Actions runs them.
/// </summary>
internal sealed class SdkRepositoryFolder : IDisposable
{
    private static readonly TimeSpan Bound = TimeSpan.FromMinutes(15);

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-sdk-repository-");

    public void Dispose() => folder.Delete(recursive: true);

    /// <summary>The place in the folder of this file of the repository.</summary>
    public string Place(string path) => Path.Combine(folder.FullName, path);

    /// <summary>The files of the pull request of the initialisation of this contract of the references, written in the folder.</summary>
    public async Task<SdkFiles> InitialisedAsync(string api, string version, string contract, CancellationToken token) =>
        await InitialisedAsync(new SdkContract(ApiIdentity.Of(api, version),
            await File.ReadAllTextAsync(SharedInfrastructure.Simulation("reference/kiota-client/" + contract), token)), token);

    /// <summary>The files of the pull request of the initialisation of this contract, written in the folder.</summary>
    public async Task<SdkFiles> InitialisedAsync(SdkContract contract, CancellationToken token)
    {
        var project = SdkProject.Of(contract.Api.Name);
        var projects = new KiotaSdkProjects((plan, repository, cancellation) => ClientGenerationModule.GenerateAsync(plan, Environment.GetEnvironmentVariable("PATH"), repository, cancellation),
            new PinnedKiota());
        var files = (await projects.GeneratedAsync(project, contract, token)).And(projects.CreatedOnce(project, contract));
        foreach (var file in files.All)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Place(file.Path))!);
            await File.WriteAllTextAsync(Place(file.Path), file.Content, token);
        }

        return files;
    }

    /// <summary>The steps of this job of the CI that run a command, in order, each with the variables of the job and its own.</summary>
    public static IReadOnlyList<CiStep> Steps(SdkFiles files, string job)
    {
        var workflow = new YamlStream();
        workflow.Load(new StringReader(Assert.Single(files.All, file => file.Path == ".github/workflows/ci.yml").Content));
        var jobs = (YamlMappingNode)((YamlMappingNode)workflow.Documents[0].RootNode).Children["jobs"];
        Assert.Contains(job, jobs.Children.Keys.Select(key => key.ToString()));
        var described = (YamlMappingNode)jobs.Children[job];
        return
        [
            .. ((YamlSequenceNode)described.Children["steps"]).Children.Cast<YamlMappingNode>()
                .Where(step => step.Children.ContainsKey("run"))
                .Select(step => new CiStep(step.Children["run"].ToString().Trim(), [.. Variables(described), .. Variables(step)])),
        ];
    }

    /// <summary>A command of the CI, run by bash in the folder with the dotnet of these tests, no MSBuild node left behind.</summary>
    public Task<ProcessRun> RunAsync(string command, CancellationToken token) => RunAsync(new CiStep(command, []), token);

    /// <summary>A step of the CI, run by bash in the folder with its variables and the dotnet of these tests.</summary>
    public Task<ProcessRun> RunAsync(CiStep step, CancellationToken token)
    {
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host ? Path.GetDirectoryName(host) + ":" : string.Empty;
        return ProcessRun.Of("env", [$"PATH={dotnet}{Environment.GetEnvironmentVariable("PATH")}", "MSBUILDDISABLENODEREUSE=1", .. step.Variables, "bash", "-e", "-c", step.Command],
            folder.FullName, Bound, token);
    }

    private static IEnumerable<string> Variables(YamlMappingNode node) =>
        node.Children.TryGetValue("env", out var variables)
            ? ((YamlMappingNode)variables).Children.Select(variable => variable.Key + "=" + variable.Value)
            : [];
}

/// <summary>A step of a CI that runs a command: the command, and its variables as <c>NAME=value</c>.</summary>
internal sealed record CiStep(string Command, IReadOnlyList<string> Variables);
