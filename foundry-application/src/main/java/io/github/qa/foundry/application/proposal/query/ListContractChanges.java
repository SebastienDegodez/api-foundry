package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the pull requests the team space opened to correct or update a
 * contract (E1.13).
 */
public record ListContractChanges(TeamSpaceId teamSpaceId) {
}
