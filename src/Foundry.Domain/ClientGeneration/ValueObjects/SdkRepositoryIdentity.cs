namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What a forge knows an SDK repository by (EP-007): its identifier, which a fork or a repository created again under the same
/// name does not have, and its default branch.
/// </summary>
public sealed record SdkRepositoryIdentity(string Id, string DefaultBranch)
{
    /// <summary>Whether this run is one of this repository, on its default branch: what its team merged, nothing else.</summary>
    public bool Admits(PipelineRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        return run.RepositoryId == Id && run.Trigger.IsOnBranch(DefaultBranch);
    }
}
