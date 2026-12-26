namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Refusal: the contract refers to another document (<c>./common.yaml#/components/schemas/Money</c>), which Foundry never
/// follows (FR-401); nothing is written.
/// </summary>
public sealed class HeldContractNotSelfContainedException(string reference) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "HeldContractNotSelfContained";

    /// <summary>The first reference that leaves the contract, as it writes it.</summary>
    public string Reference { get; } = reference;
}
