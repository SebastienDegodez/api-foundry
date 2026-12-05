namespace Foundry.Domain.Contract;

/// <summary>What a rule sees in a contract: what it names and where (E1.9). The rule's level is not its business.</summary>
public sealed record Observation(FindingArguments Arguments, Locations Locations);
