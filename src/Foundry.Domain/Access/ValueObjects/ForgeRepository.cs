using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>A repository as its forge knows it now (EP-007): its identifiers, and its default branch, with the name it now has.</summary>
public sealed record ForgeRepository(ForgeRepositoryId Id, DefaultBranch Branch)
{
    /// <summary>The name it has now, whatever the one it was asked by.</summary>
    public RepositoryName Name => Branch.Repository;

    /// <summary>Whether this is still the repository authorised, held by the same account, and the run one of its default branch.</summary>
    public bool Runs(WorkflowRun run, PipelineGrant grant) => Id == grant.Repository && run.Start.IsTrustedOn(Branch.Name);
}
