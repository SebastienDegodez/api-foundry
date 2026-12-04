package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the flows this team space binds to an API in
 * its {@code .foundry/mappings.yaml} (E2.4, PRD §14).
 */
public record RetrieveTrafficMappings(TeamSpaceId teamSpaceId) {
}
