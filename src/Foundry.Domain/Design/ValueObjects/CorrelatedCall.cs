namespace Foundry.Domain.Design;

/// <summary>An observed call as the journeys read it: its method and path, and what correlates it (E3.1, §14 H9).</summary>
public sealed record CorrelatedCall(CallTarget Target, CallMarks Marks);
