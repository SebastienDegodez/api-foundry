package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command of the open host service: discard for good this value of this field
 * in the team space (E4.2, E4.7), by its author.
 */
public record DiscardTeamValue(TeamSpaceId teamSpaceId, String field, String value, String author) {
}
