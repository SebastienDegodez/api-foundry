package io.github.qa.foundry.app.shared;

/** A refused request as JSON: the core's reason and the message shown. */
public record Refusal(String reason, String message) {
}
