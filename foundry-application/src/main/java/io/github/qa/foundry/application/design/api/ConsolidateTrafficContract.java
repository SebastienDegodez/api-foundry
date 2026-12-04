package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of Test design's open host service: the OpenAPI document consolidated
 * from the traffic of one flow of the team space that has no contract (E2.4),
 * the flow named by its {@code service.name} as observed.
 */
public record ConsolidateTrafficContract(TeamSpaceId teamSpaceId, String flow) {
}
