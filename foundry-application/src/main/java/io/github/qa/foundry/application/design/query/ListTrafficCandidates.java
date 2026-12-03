package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the APIs of this team space that received traffic, each with its
 * candidate examples attached to its operations (E2.3).
 */
public record ListTrafficCandidates(TeamSpaceId teamSpaceId) {
}
