package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the memory of the caller's team space (E4.2): the values proposed for
 * promotion and the files already promoted.
 */
public record RetrieveTeamMemory(TeamSpaceId teamSpaceId) {
}
