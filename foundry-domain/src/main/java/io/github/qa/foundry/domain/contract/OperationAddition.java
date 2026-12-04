package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * An operation the traffic uses and the contract does not document, added to it
 * in the « add the new operations » mode (E2.13, E1.15): its method and path,
 * and what it declares.
 */
public record OperationAddition(OperationKey operation, AddedOperation addition) implements ContractEdit {
}
