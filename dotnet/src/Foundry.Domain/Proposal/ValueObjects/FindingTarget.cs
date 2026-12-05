namespace Foundry.Domain.Proposal;

/// <summary>Where a check found something: the document and the detail it names.</summary>
public sealed record FindingTarget(DocumentPath Path, FindingDetail Detail);
