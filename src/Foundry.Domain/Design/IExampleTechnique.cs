namespace Foundry.Domain.Design;

/// <summary>
/// A test design technique (E1.2), the one extension point of the design: for one operation, the examples it designs,
/// each labelled with the technique and, for a catalogue technique, its versioned algorithm (E1.12), and what it
/// reports instead of inventing an example: the fields it could not cover and the notices on the operation. Each value
/// of an example is resolved with the generation's <see cref="ValueResolution"/> (E1.8). Each technique names its
/// examples with its own prefix, so two techniques never name two examples alike. Pure and deterministic.
/// <see cref="ExampleDesigner"/> runs an ordered list of techniques; <see cref="AlgorithmCatalog"/> gives the
/// technique of each <see cref="Technique"/> code.
/// </summary>
public interface IExampleTechnique
{
    /// <summary>What its examples and what it could not cover cite.</summary>
    ExampleLabel Label { get; }

    ExampleDesign Design(ContractOperation operation, ValueResolution resolution);

    /// <summary>What the technique designs for each operation, in contract order.</summary>
    ExampleDesign Design(IExampleContract contract, ValueResolution resolution)
    {
        ValueResolution design = resolution.Renewed();
        return contract.Design(operation => Design(operation, design));
    }
}
