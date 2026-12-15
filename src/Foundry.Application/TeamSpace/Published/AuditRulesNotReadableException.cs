namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Refusal: the team's <c>.foundry/rules/audit.yaml</c> is not the mapping Foundry reads (E1.18): <c>version</c>, a whole
/// number from 1, <c>sets</c>, a list of names, <c>levels</c>, a mapping of rule to level. The entry point picks the
/// message.
/// </summary>
public sealed class AuditRulesNotReadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "AuditRulesNotReadable";

    public AuditRulesNotReadableException()
        : base(Reason)
    {
    }

    public AuditRulesNotReadableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
