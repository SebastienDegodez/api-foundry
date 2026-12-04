package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the values the team space discarded for good
 * (E4.2, E4.7).
 */
public record RetrieveDiscardedValues(TeamSpaceId teamSpaceId) {
}
