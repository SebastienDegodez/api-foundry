namespace Foundry.Domain.Proposal;

/// <summary>
/// Why the schema of the contract refuses an edited value (E5.5), as a reason code the entry point turns into a
/// message. <c>ExternalReference</c>: the contract refers to another document, never followed, so the value cannot
/// be checked and is refused rather than let through.
/// </summary>
public enum ConformanceReason
{
    RequiredField,
    EmptyValue,
    OutOfEnum,
    WrongType,
    BelowMinimum,
    AboveMaximum,
    TooShort,
    TooLong,
    PatternMismatch,
    FormatMismatch,
    OutOfContract,
    ExternalReference,
}

/// <summary>The written form of a <see cref="ConformanceReason"/>.</summary>
public static class ConformanceReasonExtensions
{
    /// <summary>The code of the reason: <c>RequiredField</c>.</summary>
    public static string Code(this ConformanceReason reason) => reason.ToString();
}
