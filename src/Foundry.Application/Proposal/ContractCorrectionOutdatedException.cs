namespace Foundry.Application.Proposal;

/// <summary>
/// Refusal: the contract, its audit or its correction changed since the person previewed it, so the pull request would
/// not hold the patch she read (E1.15, E2.4). Nothing is written; she previews it again. Names the contract key.
/// </summary>
public sealed class ContractCorrectionOutdatedException(string contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractCorrectionOutdated";

    /// <summary>The key of the contract as asked.</summary>
    public string Contract { get; } = contract;
}
