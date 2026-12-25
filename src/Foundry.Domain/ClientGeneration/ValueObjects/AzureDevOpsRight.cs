namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The rights Foundry's identity needs on an SDK repository of Azure DevOps (EP-007), by the code its name is written from in
/// the language of the person (<c>sdk.right.code.write</c>: « écrire le code »).
/// </summary>
public static class AzureDevOpsRight
{
    public const string ReadCode = "code.read";

    /// <summary>Push, and create the branch of the pull request.</summary>
    public const string WriteCode = "code.write";

    public const string ContributeToPullRequests = "pullRequests.contribute";

    public const string CreatePipeline = "pipelines.create";

    public const string RunBuild = "builds.run";

    /// <summary>Ask Azure DevOps for its own rights: without it, Foundry knows none of the others.</summary>
    public const string ReadRights = "rights.read";

    /// <summary>The rights an SDK repository needs, in the order a refusal names them.</summary>
    public static IReadOnlyList<string> SdkNeeds { get; } = [ReadCode, WriteCode, ContributeToPullRequests, CreatePipeline, RunBuild];
}
