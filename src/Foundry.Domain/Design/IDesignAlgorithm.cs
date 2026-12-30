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

    /// <summary>Whether the field asks for a value too long to be designed, which <see cref="Values"/> then leaves out.</summary>
    bool LeavesOut(SchemaSpecification field) => false;
}
