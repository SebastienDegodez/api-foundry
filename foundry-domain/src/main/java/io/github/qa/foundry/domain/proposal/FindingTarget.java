package io.github.qa.foundry.domain.proposal;

/**
 * Where a check found something: the file's path and the detail, such as the
 * unknown property ({@code comment}), the operation key or the kind of secret.
 */
public record FindingTarget(String path, String detail) {
}
