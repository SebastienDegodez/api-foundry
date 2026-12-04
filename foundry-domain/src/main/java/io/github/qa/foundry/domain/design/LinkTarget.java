package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Optional;

/**
 * The operation a link leads to: by its {@code operationId}, or by a local
 * {@code operationRef} read as an operation key.
 */
public record LinkTarget(Optional<String> identifier, Optional<OperationKey> operation) {
}
