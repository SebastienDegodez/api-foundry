package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Published query: whether the team space allows Foundry to accept items on its
 * own above its confidence threshold, and that threshold (E4.3, E1.13).
 */
public record RetrieveAutomaticAcceptance(TeamSpaceId teamSpaceId) {
}
