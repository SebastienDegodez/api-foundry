package io.github.qa.foundry.application.proposal.api;

/**
 * Published record: the scenario a submitted item comes from, its reference
 * ({@code features/pastry.feature#commander-un-millefeuille}) and the origin of
 * its link ({@code tag}, {@code reference}, {@code pattern}) (E1.3).
 */
public record ScenarioDraft(String reference, String link) {
}
