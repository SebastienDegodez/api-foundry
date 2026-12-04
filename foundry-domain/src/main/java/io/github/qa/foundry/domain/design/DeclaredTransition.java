package io.github.qa.foundry.domain.design;

/**
 * A transition a team declares in its dictionary for a state field (E3.5, §14):
 * {@code status}, {@code PENDING} to {@code CANCELLED}.
 */
public record DeclaredTransition(String field, StateTransition transition) {
}
