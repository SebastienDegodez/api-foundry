namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: no finding of the contract is corrected, so there is no line to change and no pull request to open (E1.15).
/// Names the contract key.
/// </summary>
public sealed class ContractCorrectionEmptyException(string contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractCorrectionEmpty";

    /// <summary>The key of the contract as asked.</summary>
    public string Contract { get; } = contract;
}
