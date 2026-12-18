namespace Foundry.Domain.Catalogue;

/// <summary>The proposal a notice is about and the versions it compares: in force → proposed (FR-303).</summary>
public sealed record NoticedVersion(VersionProposal Proposal, ComparedVersions Versions);
