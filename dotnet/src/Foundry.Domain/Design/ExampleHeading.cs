using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What names and labels an example: its key within its operation, and the technique, algorithm and scenario that
/// produced it (E1.2, E1.3, E1.12).
/// </summary>
public sealed record ExampleHeading(ExampleKey Key, ExampleLabel Label)
{
    internal OperationKey Operation() => Key.Operation;

    /// <summary>The example's name within its operation.</summary>
    internal string Name() => Key.Name.Value;

    internal Technique Technique() => Label.Technique;

    internal AlgorithmReference? Algorithm() => Label.Algorithm();

    internal ScenarioTrace? Scenario() => Label.Scenario;
}
