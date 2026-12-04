package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the source this team space designates primary
 * for the contracts both Microcks and its repository hold (E2.4, PRD §10).
 */
public record RetrievePrimarySource(TeamSpaceId teamSpaceId) {
}
