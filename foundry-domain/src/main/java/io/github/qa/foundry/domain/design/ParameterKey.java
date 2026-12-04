package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/** A query parameter name, observed on the calls of one operation. */
public record ParameterKey(OperationKey operation, String name) {
}
