namespace Foundry.Application.ContractAudits.Published;

/// <summary>Why a contract cannot be read: for an audit, or, when it is of no sort Foundry scores, for its points.</summary>
public enum ContractNotReadableReason
{
    NotOpenApi,
    TooLarge,
    Aliases,
    DuplicateKey,
    LongKeys,
    NeitherOpenApiNorAsyncApi,
}

/// <summary>The reason codes as the log and the entry points spell them (<c>NOT_OPENAPI</c>).</summary>
public static class ContractNotReadableReasons
{
    public static string Code(this ContractNotReadableReason reason) => reason switch
    {
        ContractNotReadableReason.NotOpenApi => "NOT_OPENAPI",
        ContractNotReadableReason.TooLarge => "TOO_LARGE",
        ContractNotReadableReason.Aliases => "ALIASES",
        ContractNotReadableReason.DuplicateKey => "DUPLICATE_KEY",
        ContractNotReadableReason.LongKeys => "LONG_KEYS",
        ContractNotReadableReason.NeitherOpenApiNorAsyncApi => "NEITHER_OPENAPI_NOR_ASYNCAPI",
        _ => throw new ArgumentOutOfRangeException(nameof(reason)),
    };
}

/// <summary>Refusal: the contract is not an OpenAPI 3 document the audit can walk; the reason says why (E1.9).</summary>
public sealed class ContractNotReadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Code = "ContractNotReadable";

    public ContractNotReadableException(ContractNotReadableReason reason, Exception cause)
        : base(Code, cause) => Reason = reason;

    public ContractNotReadableException(ContractNotReadableReason reason)
        : base(Code) => Reason = reason;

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
