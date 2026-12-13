namespace Foundry.Domain.Catalogue;

/// <summary>
/// What the pass of the catalogue read of the use of an API (FR-102, FR-104): its contract / traffic divergences (EP-001-S10)
/// and the examples a merged pull request delivered for it (EP-001-S07).
/// </summary>
public sealed record ApiEvidence(TrafficDivergences Divergences, ApiExamples Examples);
