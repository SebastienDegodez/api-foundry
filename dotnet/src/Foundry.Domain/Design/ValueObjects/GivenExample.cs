namespace Foundry.Domain.Design;

/// <summary>
/// The example a step of an existing Arazzo is given: its operation and named example, and whether it is reused or
/// designed with the values it takes.
/// </summary>
public sealed record GivenExample(ChosenExample Chosen, ExampleProvenance Provenance) : IStepOutcome;
