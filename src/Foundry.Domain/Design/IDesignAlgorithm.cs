using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A versioned algorithm of the catalogue (E1.12): for one field, the values to try. Pure and deterministic.
/// Implementations are declared explicitly in the built-in catalogue.
/// </summary>
public interface IDesignAlgorithm
{
    AlgorithmReference Reference { get; }

    IReadOnlyList<DesignedValue> Values(SchemaSpecification field);

    /// <summary>
    /// Whether the value is only one among those that would do as well, so that an example already sending the same request
    /// covers it; no by default: a boundary is a value of its own.
    /// </summary>
    bool StandsForItsPartition(DesignedValue value) => false;
}
