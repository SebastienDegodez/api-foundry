namespace Foundry.Domain.Design;

/// <summary>The two sources that declare the same algorithm in the same version, in declaration order (PRD §8).</summary>
public sealed record ConflictingSources(AlgorithmSource First, AlgorithmSource Second);
