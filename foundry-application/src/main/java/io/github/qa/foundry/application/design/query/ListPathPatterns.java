package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the path patterns of a team space's traffic, named by
 * {@code path.naming v1} and decided by its members (E2.8, E2.12).
 */
public record ListPathPatterns(TeamSpaceId teamSpaceId) {
}
