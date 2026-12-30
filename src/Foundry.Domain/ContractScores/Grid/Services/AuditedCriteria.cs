namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// What the audit of a contract already tells of a criterion: the rules that name the same defect, so that a team reads it once. A criterion
/// that asks for more than its rule (<c>permitted-values</c> beside <c>security.unbounded-inputs</c>) is not among them.
/// </summary>
internal static class AuditedCriteria
{
    /// <summary>Whether one of these rules, found by the audit, tells what lacks on this criterion.</summary>
    internal static bool Tell(string criterion, IReadOnlySet<string> found) => criterion switch
    {
        "conforming-examples" => found.Contains("audit.examples"),
        "declared-errors" => found.Contains("audit.expected-errors") || found.Contains("audit.error-responses") || found.Contains("security.forbidden-responses"),
        "call-limit" => found.Contains("security.rate-limits"),
        "declared-access" => found.Contains("security.authentication"),
        "encrypted-calls" => found.Contains("security.transport"),
        _ => false,
    };
}
