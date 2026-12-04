package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the coverage of each contract this team space owns or shares by its
 * traffic, in both directions (E2.18).
 */
public record MeasureContractCoverage(TeamSpaceId teamSpaceId) {
}
