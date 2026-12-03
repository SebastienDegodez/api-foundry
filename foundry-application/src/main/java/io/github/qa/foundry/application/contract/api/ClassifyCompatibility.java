package io.github.qa.foundry.application.contract.api;

/**
 * Query of the open host service of Contract governance (E1.14): how the
 * proposed contract text changes the current one for its consumers.
 */
public record ClassifyCompatibility(String current, String proposed) {
}
