namespace Foundry.Application.ContractAudits;

/// <summary>
/// Stands in, in Contract governance, for Team context's AuditRulesNotReadableException.
/// Refusal: the audit rules of the team cannot be read (E1.18). The adapter that reads them through Team context translates
/// its refusal into this one, so that Contract governance catches only its own.
/// </summary>
public sealed class AuditRulesUnreadableException : Exception
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "AuditRulesNotReadable";

    public AuditRulesUnreadableException()
        : base(Reason)
    {
    }

    public AuditRulesUnreadableException(Exception cause)
        : base(Reason, cause)
    {
    }
}
