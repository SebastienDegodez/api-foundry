namespace Foundry.Domain.Design;

/// <summary>
/// An operation the calls used: their method and the pattern of their path, and where that pattern stands (E2.12).
/// </summary>
public sealed record DecidedOperation(TrafficOperation Operation, PatternStatus Status)
{
    /// <summary>
    /// Whether its path pattern is only proposed, neither confirmed nor corrected by a person: an update adds no such
    /// operation, the preview lists it as left out (E2.12, E2.13).
    /// </summary>
    public bool PatternOnlyProposed => Status == PatternStatus.Proposed;
}
