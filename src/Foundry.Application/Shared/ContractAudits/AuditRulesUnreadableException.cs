namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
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
