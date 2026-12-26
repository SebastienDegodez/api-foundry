namespace Foundry.Domain.Access;

/// <summary>A repository as its forge knows it now (EP-007): its identifiers, and its default branch.</summary>
public sealed record ForgeRepository(ForgeRepositoryId Id, string DefaultBranch)
{
    /// <summary>Whether this is still the repository authorised, held by the same account, and the run one of its default branch.</summary>
    public bool Runs(WorkflowRun run, PipelineGrant grant) => Id == grant.Repository && run.Start.IsTrustedOn(DefaultBranch);
}
