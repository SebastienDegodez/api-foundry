namespace Foundry.Domain.Design;

/// <summary>The request of an observed call: its target and what it sends.</summary>
public sealed record ObservedRequest(CallTarget Target, ObservedInput Input);
