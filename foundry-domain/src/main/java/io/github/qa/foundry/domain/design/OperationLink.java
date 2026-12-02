package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * The operation a scenario is linked to, and the origin of the link
 * ({@code tag}, {@code reference}, {@code pattern}) (E1.3).
 */
public record OperationLink(OperationKey operation, LinkOrigin origin) {
}
