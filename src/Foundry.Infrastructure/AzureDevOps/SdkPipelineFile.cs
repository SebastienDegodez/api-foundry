namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// A pipeline Foundry gives an SDK repository on Azure DevOps (EP-007): its file, at the root of the repository, and what its name adds to the one
/// of the repository, as two pipelines of a project never have the same one.
/// </summary>
internal sealed record SdkPipelineFile(string Path, string Suffix)
{
    /// <summary>The CI: it publishes, tests and checks the generated code.</summary>
    public static SdkPipelineFile Checks { get; } = new("azure-pipelines.yml", string.Empty);

    /// <summary>The regeneration of the client, that Foundry runs for each new contract and that runs every night by itself.</summary>
    public static SdkPipelineFile Regeneration { get; } = new("azure-pipelines-regenerate.yml", "-regenerate");
}
