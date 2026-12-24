using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The pipeline of an SDK repository on Azure DevOps (EP-007): a file <c>azure-pipelines.yml</c> creates none, and a pull request
/// of Azure Repos starts none without a branch policy. Foundry finds the pipeline of that file of the repository
/// (<c>GET …/_apis/build/definitions?repositoryId=…&amp;yamlFilename=…</c>), else creates it, named as the repository
/// (<c>POST …/_apis/pipelines</c>), then runs it on the branch (<c>POST …/_apis/pipelines/{id}/runs</c>). It asks for nothing to
/// authorise: the file runs on the agents Microsoft hosts, open to every pipeline, and reads its own repository alone. A
/// request Azure DevOps refuses for anything but a missing right (a name taken, a pipeline disabled) is <see cref="SdkPipelineRefusedException"/>.
/// </summary>
internal sealed class AzureDevOpsSdkPipelines(AzureDevOpsApi api, RepositoryName repository, AzureDevOpsSdkRepository found)
{
    /// <summary>The file of the pipeline, at the root of the repository.</summary>
    public const string File = "azure-pipelines.yml";

    /// <summary>Runs the pipeline of the repository on this branch (<c>refs/heads/…</c>), created when it has none.</summary>
    public async Task RunAsync(string branch, CancellationToken cancellation)
    {
        var known = Taken(await api.GetAsync(found.Named.BuildDefinitions() + "?repositoryId=" + found.Id + "&repositoryType=TfsGit&yamlFilename=" + File
            + "&includeAllProperties=true", cancellation).ConfigureAwait(false), AzureDevOpsRight.CreatePipeline);
        var id = known.Path("value").Elements().Select(definition => definition.Path("id").AsText()).FirstOrDefault()
            ?? await CreatedAsync(cancellation).ConfigureAwait(false);
        Taken(await api.PostAsync(found.Named.Pipelines() + "/" + id + "/runs", new JsonObject
        {
            ["resources"] = new JsonObject { ["repositories"] = new JsonObject { ["self"] = new JsonObject { ["refName"] = branch } } },
        }, cancellation).ConfigureAwait(false), AzureDevOpsRight.RunBuild);
    }

    private async Task<string> CreatedAsync(CancellationToken cancellation) =>
        Taken(await api.PostAsync(found.Named.Pipelines(), new JsonObject
        {
            ["name"] = found.Named.Name,
            ["folder"] = "\\",
            ["configuration"] = new JsonObject
            {
                ["type"] = "yaml",
                ["path"] = File,
                ["repository"] = new JsonObject { ["id"] = found.Id, ["type"] = "azureReposGit" },
            },
        }, cancellation).ConfigureAwait(false), AzureDevOpsRight.CreatePipeline).Path("id").AsText();

    private JsonTree Taken(AzureDevOpsAnswer answer, string right) =>
        answer.Status is >= 400 and < 500 && !answer.Forbidden() ? throw new SdkPipelineRefusedException(repository) : AzureDevOpsSdkRepository.Granted(answer, right);
}
