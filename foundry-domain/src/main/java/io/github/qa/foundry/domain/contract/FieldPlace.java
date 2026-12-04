package io.github.qa.foundry.domain.contract;

/**
 * A field of a call: its part, {@code request} or the status that answered it
 * ({@code 201}), and its trail (E2.9).
 */
public record FieldPlace(String part, FieldTrail trail) {
}
