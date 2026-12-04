package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published command: a person of the team space wrote this value, as JSON text,
 * at this path of an item's example (E4.2, E5.1); the team memory learns it
 * when it may.
 */
public record RememberCorrection(TeamSpaceId teamSpaceId, String path, String value, String author) {
}
