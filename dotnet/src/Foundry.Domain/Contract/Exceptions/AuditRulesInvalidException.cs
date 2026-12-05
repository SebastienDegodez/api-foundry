namespace Foundry.Domain.Contract;

/// <summary>
/// Refusal: the team's <c>.foundry/rules/audit.yaml</c> names a set, a rule or a level Foundry does not know (E1.18): a
/// typo never silently leaves a rule on. The core returns the reason and the entry; the entry point picks the message.
/// </summary>
public sealed class AuditRulesInvalidException(string entry) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "AuditRulesInvalid";

    /// <summary>The entry as written: <c>audit.nameing</c>, <c>loud</c>, <c>owasp</c>.</summary>
    public string Entry { get; } = entry;
}
