package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.ContractOrigin;

/**
 * Query: the audit of one contract text, recording nothing (E1.9, E1.19, E1.6):
 * what {@code foundry audit} asks in a pipeline.
 */
public record AuditContract(ContractOrigin origin, String content) {
}
