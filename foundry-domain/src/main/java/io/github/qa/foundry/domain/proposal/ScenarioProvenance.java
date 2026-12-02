package io.github.qa.foundry.domain.proposal;

/**
 * The scenario a review item comes from (E1.3): its reference and the origin of
 * its link ({@code tag}, {@code reference}, {@code pattern}).
 */
public record ScenarioProvenance(String reference, String link) {
}
