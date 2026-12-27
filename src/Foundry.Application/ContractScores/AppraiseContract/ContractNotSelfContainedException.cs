namespace Foundry.Application.ContractScores;

/// <summary>Refusal: the contract refers to another document, which Foundry never reads (§11 Isolation).</summary>
public sealed class ContractNotSelfContainedException(string reference) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ContractNotSelfContained";

    /// <summary>The first reference that leaves the contract, as it writes it.</summary>
    public string Reference { get; } = reference;
}
