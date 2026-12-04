package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the primary and secondary source of each contract of this team space,
 * the secondary compared with its primary (E2.4).
 */
public record ListContractSources(TeamSpaceId teamSpaceId) {
}
