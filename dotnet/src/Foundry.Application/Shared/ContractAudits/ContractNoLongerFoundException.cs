namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Refusal: the source of an audited contract no longer holds it, or does not answer (E1.9): it cannot be corrected
/// until it is audited again. Names the contract key; the entry point picks the message.
/// </summary>
public sealed class ContractNoLongerFoundException(string contract) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ContractNoLongerFound";

    /// <summary>The key of the contract as asked.</summary>
    public string Contract { get; } = contract;
}
