namespace Foundry.Domain.Design;

/// <summary>How a step calls an operation, and what the operation answers.</summary>
public sealed record OperationFacts(OperationAddress Address, OperationBehaviour Behaviour);
