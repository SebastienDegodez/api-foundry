package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * A response added to an operation the traffic answers with a status it does
 * not declare (E2.10, E1.15): the operation, as the contract writes it, and the
 * response, « Observed response ».
 */
public record StatusDeclaration(OperationKey operation, AddedResponse response) implements ContractEdit {
}
