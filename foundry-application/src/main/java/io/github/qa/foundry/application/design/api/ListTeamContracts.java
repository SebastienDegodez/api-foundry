package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of Test design's open host service: the contracts of this team space,
 * in Microcks and in its repository, for Contract governance to audit (E1.9,
 * E1.1).
 */
public record ListTeamContracts(TeamSpaceId teamSpaceId) {
}
