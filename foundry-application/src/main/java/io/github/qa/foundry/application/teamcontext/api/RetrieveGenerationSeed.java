package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the seed a generation of this team space
 * draws from (E1.7).
 */
public record RetrieveGenerationSeed(TeamSpaceId teamSpaceId) {
}
