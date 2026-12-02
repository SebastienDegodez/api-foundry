package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: may this proposal leave Foundry, check by
 * check (E1.10)?
 */
public record CheckDelivery(String proposalId, TeamSpaceId teamSpaceId) {
}
