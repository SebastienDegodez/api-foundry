namespace Foundry.Domain.Design;

/// <summary>
/// An operation the calls used: their method and the pattern of their path, and where that pattern stands (E2.12).
/// </summary>
public sealed record DecidedOperation(TrafficOperation Operation, PatternStatus Status);
