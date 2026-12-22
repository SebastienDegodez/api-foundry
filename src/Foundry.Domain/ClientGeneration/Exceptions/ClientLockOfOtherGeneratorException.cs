namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: another version of the generator than the pinned one wrote the client (FR-505): the code generated at the version
/// aimed at would differ for another reason than the contract, and a line it breaks would be blamed on a change.
/// </summary>
public sealed class ClientLockOfOtherGeneratorException(GeneratorVersion locked, GeneratorVersion pinned) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientLockOfOtherGenerator";

    /// <summary>The version that wrote the client and its lock.</summary>
    public GeneratorVersion Locked { get; } = locked;

    public GeneratorVersion Pinned { get; } = pinned;
}
