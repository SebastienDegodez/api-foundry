package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the flows this team space observes, each bound to its contract or
 * listed unmatched (E2.4, §14).
 */
public record BindTrafficFlows(TeamSpaceId teamSpaceId) {
}
