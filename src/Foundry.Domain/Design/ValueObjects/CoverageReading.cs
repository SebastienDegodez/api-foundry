namespace Foundry.Domain.Design;

/// <summary>
/// What a measure reads besides the contract and its calls: the paths of the team space (<see cref="PathReading"/>) and
/// the query parameters that carry a credential, never listed (E2.17, §11 Données).
/// </summary>
public sealed record CoverageReading(PathReading Paths, HiddenParameters Hidden);
