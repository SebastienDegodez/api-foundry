package io.github.qa.foundry.app.proposal;

/**
 * The item a person decides on, as JSON: its operation and its name, and the
 * reason they give, if any.
 */
public record ItemDecision(String operation, String itemName, String reason) {
}
