namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the contract was read in Microcks, not in the team's repository (E2.4): Foundry changes only the primary
/// source, through a pull request, and never writes to Microcks. Names the contract key.
/// </summary>
public sealed class ContractNotInRepositoryException(string contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractNotInRepository";

    /// <summary>The key of the contract as asked.</summary>
    public string Contract { get; } = contract;
}
