using System.Text.Json.Nodes;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The pipelines of an SDK repository on Azure DevOps (EP-007), each the one of a file (<see cref="SdkPipelineFile"/>): a file creates none, and a
/// pull request of Azure Repos starts none without a branch policy. Foundry finds the pipeline of that file of the repository, by its file rather
/// than by an identifier it would have to keep, so that one a person deleted or created is taken as it is
/// (<c>GET …/_apis/build/definitions?repositoryId=…&amp;yamlFilename=…</c>), else creates it, named after the repository
/// (<c>POST …/_apis/pipelines</c>), then runs it on the branch (<c>POST …/_apis/pipelines/{id}/runs</c>). It asks for nothing to
/// authorise: the file runs on the agents Microsoft hosts, open to every pipeline, and reads its own repository alone. A
/// request Azure DevOps does not take (400, 409: a name taken, a pipeline disabled), or a pipeline paused, is
/// <see cref="SdkPipelineRefusedException"/>; any other failure is one of Azure DevOps.
/// </summary>
internal sealed class AzureDevOpsSdkPipelines(AzureDevOpsApi api, RepositoryName repository, AzureDevOpsSdkRepository found)
{
    private const int NotValid = 400;
    private const int Conflict = 409;

    /// <summary>
    /// Runs the pipeline of this file on this branch (<c>refs/heads/…</c>), created when the repository has none, told these parameters; the page of
    /// the run.
    /// </summary>
    public async Task<Uri> RunAsync(SdkPipelineFile file, string branch, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellation)
    {
        var id = await RequireAsync(file, cancellation).ConfigureAwait(false);
        var request = new JsonObject
        {
            ["resources"] = new JsonObject { ["repositories"] = new JsonObject { ["self"] = new JsonObject { ["refName"] = branch } } },
        };
        if (parameters.Count > 0)
        {
            request["templateParameters"] = new JsonObject(parameters.Select(parameter => KeyValuePair.Create(parameter.Key, (JsonNode?)parameter.Value)));
        }

        var run = await api.PostAsync(found.Named.Pipelines() + "/" + id + "/runs", request, cancellation).ConfigureAwait(false);
        return Refused(run) ? throw new SdkPipelineRefusedException(repository) : found.Named.Run(AzureDevOpsSdkRepository.Granted(run, AzureDevOpsRight.RunBuild).Path("id").AsText());
    }

    /// <summary>
    /// The pipeline of this file, created when the repository has none. Another click may create it meanwhile: it is looked for again when its creation
    /// is refused.
    /// </summary>
    public async Task<string> RequireAsync(SdkPipelineFile file, CancellationToken cancellation) =>
        await KnownAsync(file, cancellation).ConfigureAwait(false)
        ?? await CreatedAsync(file, cancellation).ConfigureAwait(false)
        ?? await KnownAsync(file, cancellation).ConfigureAwait(false)
        ?? throw new SdkPipelineRefusedException(repository);

    /// <summary>The identifier of the pipeline of the file, paused or not; none when the repository has none, or Foundry's identity may not read it.</summary>
    public async Task<string?> IdOfAsync(SdkPipelineFile file, CancellationToken cancellation)
    {
        var listed = await ListedAsync(file, cancellation).ConfigureAwait(false);
        return listed.Unreadable() ? null : listed.SucceededBody().Path("value").Elements().FirstOrDefault()?.Path("id").AsText();
    }

    private Task<AzureDevOpsAnswer> ListedAsync(SdkPipelineFile file, CancellationToken cancellation) =>
        api.GetAsync(found.Named.BuildDefinitions() + "?repositoryId=" + found.Id + "&repositoryType=TfsGit&yamlFilename=" + file.Path + "&includeAllProperties=true", cancellation);

    /// <summary>The pipeline of the file; none. A pipeline paused takes a run without starting it: it is refused as a disabled one is.</summary>
    private async Task<string?> KnownAsync(SdkPipelineFile file, CancellationToken cancellation)
    {
        var known = AzureDevOpsSdkRepository.Granted(await ListedAsync(file, cancellation).ConfigureAwait(false), AzureDevOpsRight.CreatePipeline).Path("value").Elements().FirstOrDefault();
        return known?.Path("queueStatus").AsText() == "paused" ? throw new SdkPipelineRefusedException(repository) : known?.Path("id").AsText();
    }

    /// <summary>The pipeline created; none when Azure DevOps does not take it, its name taken for instance.</summary>
    private async Task<string?> CreatedAsync(SdkPipelineFile file, CancellationToken cancellation)
    {
        var created = await api.PostAsync(found.Named.Pipelines(), new JsonObject
        {
            ["name"] = found.Named.Name + file.Suffix,
            ["folder"] = "\\",
            ["configuration"] = new JsonObject
            {
                ["type"] = "yaml",
                ["path"] = file.Path,
                ["repository"] = new JsonObject { ["id"] = found.Id, ["type"] = "azureReposGit" },
            },
        }, cancellation).ConfigureAwait(false);
        return Refused(created) ? null : AzureDevOpsSdkRepository.Granted(created, AzureDevOpsRight.CreatePipeline).Path("id").AsText();
    }

    /// <summary>Whether Azure DevOps answers that it does not take the request as it is: its name taken, its pipeline disabled, its file not valid.</summary>
    private static bool Refused(AzureDevOpsAnswer answer) => answer.Status is NotValid or Conflict;
}
