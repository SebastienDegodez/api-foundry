namespace Foundry.Application.ContractAudits;

/// <summary>Why a contract cannot be read for an audit.</summary>
public enum ContractNotReadableReason
{
    NotOpenApi,
    TooLarge,
    Aliases,
    DuplicateKey,
}

/// <summary>Refusal: the contract is not an OpenAPI 3 document the audit can walk; the reason says why (E1.9).</summary>
public sealed class ContractNotReadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Code = "ContractNotReadable";

    public ContractNotReadableException(ContractNotReadableReason reason, Exception cause)
        : base(Code, cause)
    {
        Reason = reason;
    }

    public ContractNotReadableException(ContractNotReadableReason reason)
        : base(Code)
    {
        Reason = reason;
    }

    public ContractNotReadableException(Exception cause)
        : this(ContractNotReadableReason.NotOpenApi, cause)
    {
    }

    public ContractNotReadableException()
        : this(ContractNotReadableReason.NotOpenApi)
    {
    }

    public ContractNotReadableReason Reason { get; }
}
