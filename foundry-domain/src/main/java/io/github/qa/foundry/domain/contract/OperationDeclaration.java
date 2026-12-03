package io.github.qa.foundry.domain.contract;

/**
 * What one operation declares (E1.9, E1.18): its responses and its traits.
 */
public record OperationDeclaration(DeclaredResponses responses, OperationTraits traits) {
}
