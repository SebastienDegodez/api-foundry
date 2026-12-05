namespace Foundry.Domain.Design;

/// <summary>
/// A correlation header whose name is not 1 to 64 letters, digits, <c>-</c>, <c>_</c> or <c>.</c> (§14 H9): no session
/// can be read by it.
/// </summary>
public sealed class CorrelationHeaderInvalidException() : ArgumentException(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "CorrelationHeaderInvalid";
}
