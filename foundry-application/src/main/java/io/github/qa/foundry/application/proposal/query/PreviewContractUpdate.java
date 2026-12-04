package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the pull request that would update an API's contract to its traffic
 * (E2.10, E2.13), as its author would open it.
 */
public record PreviewContractUpdate(TeamSpaceId teamSpaceId, ApiIdentity api, Reviewer author) {
}
