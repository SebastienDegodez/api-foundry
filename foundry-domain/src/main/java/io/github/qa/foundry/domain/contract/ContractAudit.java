package io.github.qa.foundry.domain.contract;

/** One contract and its audit report (E1.9). */
public record ContractAudit(AuditedContract contract, AuditReport report) {
}
