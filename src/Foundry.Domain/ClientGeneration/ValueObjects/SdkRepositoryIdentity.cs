namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a forge knows the repository of this name by now (EP-007): its identifier, which neither a fork nor a repository created
/// again under the same name shares with it, and its default branch. Read by name, it is the one of whoever holds the name:
/// whether it is still the repository Foundry knew is for <see cref="SdkContractImports.Recognises"/>.
/// </summary>
public sealed record SdkRepositoryIdentity(string Id, string DefaultBranch)
{
    /// <summary>Whether this run is a regeneration of this repository, on its default branch: what its team merged, nothing else.</summary>
    public bool Admits(PipelineRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return run.RepositoryId == Id && run.Trigger.RegeneratesOn(DefaultBranch);
    }
}
