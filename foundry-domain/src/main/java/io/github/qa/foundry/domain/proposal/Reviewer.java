package io.github.qa.foundry.domain.proposal;

/**
 * The person who decides on an item, as the entry point knows them: the name of
 * the signed-in user (E1.13).
 */
public record Reviewer(String name) {
}
