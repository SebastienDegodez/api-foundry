package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * Where the traffic departs from a contract: the operation, as the contract
 * writes it, and the field (E2.10).
 */
public record DepartedField(OperationKey operation, FieldPlace place) {
}
