namespace Foundry.Domain.ContractScores.Grid;

/// <summary>
/// What the audit of a contract already tells of a criterion: the rules that name the same defect, so that a team reads it once. A criterion
/// that asks for more than its rule (<c>permitted-values</c> beside <c>security.unbounded-inputs</c>) is not among them.
/// </summary>
internal static class AuditedCriteria
{
    private static readonly Dictionary<string, string[]> Rules = new()
    {
        ["conforming-examples"] = ["audit.examples"],
        ["declared-errors"] = ["audit.expected-errors", "audit.error-responses", "security.forbidden-responses"],
        ["call-limit"] = ["security.rate-limits"],
        ["declared-access"] = ["security.authentication"],
        ["encrypted-calls"] = ["security.transport"],
    };

    /// <summary>Whether one of these rules, found by the audit, tells what lacks on this criterion.</summary>
    internal static bool Tell(string criterion, IReadOnlySet<string> found) => Rules.TryGetValue(criterion, out var rules) && rules.Any(found.Contains);
}
