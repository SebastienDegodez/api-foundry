package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * A class of observed calls, {@code traffic.dedup v1} (E2.16): the operation
 * they matched and their signature. It holds only the contract's own values
 * (its enumerated values) and the four partitions, never an observed text, so
 * its size is bounded by the contract.
 */
record CaseKey(OperationKey operation, CaseSignature signature) {
}
