package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: what a generation of this team space needs
 * from its configuration, its seed, examples mode and language (E1.7, E1.16,
 * PRD §9).
 */
public record RetrieveGenerationSettings(TeamSpaceId teamSpaceId) {
}
