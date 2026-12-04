package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the follow-up of each divergence a team space sees, by its settings
 * and its people's decisions (E2.6, E2.10).
 */
public record ListDivergenceFollowUps(TeamSpaceId teamSpaceId) {
}
