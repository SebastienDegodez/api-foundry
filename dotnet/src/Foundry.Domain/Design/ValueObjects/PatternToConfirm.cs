namespace Foundry.Domain.Design;

/// <summary>
/// A pattern still proposed and the number of calls it holds out of the document until a person confirms it (E2.12).
/// </summary>
public sealed record PatternToConfirm(TrafficOperation Operation, int Calls);
