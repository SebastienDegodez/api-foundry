package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * A link the contract does not write, of the operation whose success response
 * gives its values ({@code POST /orders}) (E3.4).
 */
public record ProducerLink(OperationKey operation, TracedLink link) {
}
