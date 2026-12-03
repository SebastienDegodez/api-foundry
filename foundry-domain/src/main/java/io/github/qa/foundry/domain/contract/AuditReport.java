package io.github.qa.foundry.domain.contract;

/**
 * The outcome of auditing one contract (E1.9, E1.19): the ruleset that ran,
 * with the rules disabled in it (E1.18), and its findings.
 */
public record AuditReport(AuditedRuleset ruleset, Findings findings) {
}
