namespace Foundry.Domain.Catalogue;

/// <summary>The proposal a notice is about and the versions it compares: in force → proposed (FR-303).</summary>
public sealed record NoticedVersion(VersionProposal Proposal, ComparedVersions Versions)
{
    /// <summary>Whether both are about the same proposal: the same API and the same proposing pull request (Q4).</summary>
    public bool IsOfTheSameProposalAs(NoticedVersion other) => other.Proposal == Proposal;
}
