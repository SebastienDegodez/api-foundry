package io.github.qa.foundry.domain.contract;

/**
 * The outcome of auditing one contract (E1.9, E1.19): the ruleset that ran and
 * its findings.
 */
public record AuditReport(RuleIdentity ruleset, Findings findings) {
}
