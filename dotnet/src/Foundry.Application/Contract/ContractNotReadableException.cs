namespace Foundry.Application.Contract;

/// <summary>Why a contract text cannot be read.</summary>
public enum ContractNotReadableReason
{
    /// <summary>Not an OpenAPI 3.x document in YAML or JSON.</summary>
    NotOpenApi,

    /// <summary>Larger than the text a contract may hold.</summary>
    TooLarge,

    /// <summary>Aliases that loop (a recursive anchor) or expand beyond the text.</summary>
    Aliases,

    /// <summary>A key written twice in one mapping.</summary>
    DuplicateKey,
}

/// <summary>
/// Refusal: a contract text no rule can read (E1.9, E1.11), for one of the reasons of
/// <see cref="ContractNotReadableReason"/>: it is not an OpenAPI 3.x document in YAML or JSON, or it is refused before
/// being read (too large, aliases that loop or expand, a key written twice). The core returns the reason; the entry
/// point picks the message.
/// </summary>
public sealed class ContractNotReadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Code = "ContractNotReadable";

    public ContractNotReadableException(ContractNotReadableReason reason, Exception? cause = null)
        : base(Code, cause) => Reason = reason;

    public ContractNotReadableReason Reason { get; }
}
