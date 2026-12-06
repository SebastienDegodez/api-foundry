namespace Foundry.Domain.Design;

/// <summary>A declared parameter of a step and the earlier step's output that feeds it.</summary>
public sealed record ChainedInput(DeclaredParameter Parameter, LinkedOutput Output);
