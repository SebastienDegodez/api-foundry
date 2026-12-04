package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published query: the confidence threshold of the team space, under which a
 * review item is marked (E4.3, E5.3).
 */
public record RetrieveConfidenceThreshold(TeamSpaceId teamSpaceId) {
}
