namespace Foundry.Domain.ContractScores.Contract;

/// <summary>
/// A place of a contract, by the names it writes: an operation, a shared schema or a server, and the part of it, none for the
/// whole (<c>POST /claims</c> and <c>201</c>, <c>Claim</c> and <c>policyId</c>).
/// </summary>
public sealed record ContractPlace(string Owner, string? Part = null)
{
    /// <summary>What is read of each name: enough to find it, never what a trapped contract makes of it.</summary>
    private const int NameLength = 120;

    /// <summary>The place as a person reads it: <c>Claim › policyId</c>; a shared parameter of its own name is named once.</summary>
    internal string Written() => Part is null || Part == Owner ? Start(Owner) : Start(Owner) + " › " + Start(Part);

    private static string Start(string name) => name.Length > NameLength ? name[..NameLength] + "…" : name;
}

/// <summary>What a criterion judges, and that a person can find in the contract.</summary>
public interface IPlaced
{
    ContractPlace Place { get; }
}
