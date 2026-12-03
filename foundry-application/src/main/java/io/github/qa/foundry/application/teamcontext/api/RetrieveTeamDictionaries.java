package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the dictionaries of this team space, whether
 * or not it set a seed, for the naming of path parameters (E2.8).
 */
public record RetrieveTeamDictionaries(TeamSpaceId teamSpaceId) {
}
