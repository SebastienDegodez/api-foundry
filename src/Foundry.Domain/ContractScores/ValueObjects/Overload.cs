using Foundry.Domain.ContractScores.Contract;

namespace Foundry.Domain.ContractScores;

/// <summary>What is too heavy for an agent, by the one correction that lightens it, named by its code; it changes neither the points nor the status.</summary>
public sealed record Overload(string Correction, HeavyOperations Where);

/// <summary>The operations a correction lightens: how many they are, and the first of them, the heaviest at the top.</summary>
public sealed record HeavyOperations(int Count, IReadOnlyList<HeavyOperation> First)
{
    /// <summary>How many operations are kept: what is corrected in one go, the count tells the rest and the next score gives them.</summary>
    private const int Kept = 50;

    internal static HeavyOperations Of(IReadOnlyList<HeavyOperation> heaviestFirst) => new(heaviestFirst.Count, [.. heaviestFirst.Take(Kept)]);
}

/// <summary>An operation as a person reads it (<c>POST /claims</c>), and what it makes an agent carry.</summary>
public sealed record HeavyOperation(string Operation, OperationLoad Load);

/// <summary>What an operation makes an agent write, or read: the one of them that weighs too much.</summary>
public sealed record OperationLoad(SentBody? Sent, ReadList? Read);
