using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>An algorithm as the declarations found it, with its source.</summary>
public sealed record DeclaredAlgorithm(IDesignAlgorithm Algorithm, AlgorithmSource Source)
{
    internal AlgorithmReference Reference => Algorithm.Reference;
}
