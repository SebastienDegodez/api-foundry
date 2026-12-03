package io.github.qa.foundry.domain.contract;

/**
 * One operation of a contract outline (E1.9): where it is declared and the
 * responses it declares.
 */
public record OperationOutline(Location location, DeclaredResponses responses) {
}
