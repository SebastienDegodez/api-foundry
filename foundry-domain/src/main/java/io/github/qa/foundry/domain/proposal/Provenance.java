package io.github.qa.foundry.domain.proposal;

/**
 * What produced a review item: the technique, as text ({@code nominal}). A
 * later story adds the algorithm reference and the value origins (E1.12).
 */
public record Provenance(String technique) {
}
