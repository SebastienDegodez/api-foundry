package io.github.qa.foundry.app.proposal;

/** The item a person decides on, as JSON: its operation and its name. */
public record ItemDecision(String operation, String itemName) {
}
