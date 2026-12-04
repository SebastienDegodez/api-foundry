package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the links this team space declares between
 * the operations of its contracts, in {@code .foundry/dictionaries/links.yaml}
 * (E3.4).
 */
public record RetrieveTeamLinks(TeamSpaceId teamSpaceId) {
}
