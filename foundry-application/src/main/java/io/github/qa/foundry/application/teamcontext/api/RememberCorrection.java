package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published command: a person of the team space wrote this value, as JSON text,
 * at this path of an item's example of this proposal (E4.2, E5.1); the team
 * memory learns it when it may, one confirmation per proposal.
 */
public record RememberCorrection(TeamSpaceId teamSpaceId, String proposal, String path, String value, String author) {
}
