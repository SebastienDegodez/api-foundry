package io.github.qa.foundry.domain.contract;

/**
 * One thing a contract writes that a security rule reads, and where (E1.18).
 */
public record ContractMark(MarkKind kind, Location location) {
}
