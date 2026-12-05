namespace Foundry.Domain.Contract;

/// <summary>
/// A response added at the end of an operation's responses (E1.9, E1.15): the operation, where it is declared, and the
/// response it gains.
/// </summary>
public sealed record ResponseAddition(Location Operation, AddedResponse Response) : IContractEdit
{
    /// <summary>The line of the contract where the edit applies, from 1.</summary>
    public Line Line() => Operation.Line;
}
