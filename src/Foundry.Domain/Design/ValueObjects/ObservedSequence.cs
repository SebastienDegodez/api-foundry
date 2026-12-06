namespace Foundry.Domain.Design;

/// <summary>A sequence of operations and the sessions that follow it.</summary>
public sealed record ObservedSequence(OperationSequence Steps, SessionTally Tally);
