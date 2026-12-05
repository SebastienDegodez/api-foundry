namespace Foundry.Domain.Contract;

/// <summary>
/// The outcome of auditing one contract (E1.9, E1.19): the ruleset that ran, with the rules disabled in it (E1.18), and
/// its findings.
/// </summary>
public sealed record AuditReport(AuditedRuleset Ruleset, Findings Findings);
