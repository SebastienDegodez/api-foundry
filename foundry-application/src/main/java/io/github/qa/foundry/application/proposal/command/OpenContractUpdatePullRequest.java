package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: open the pull request that updates an API's contract to its traffic,
 * the one previewed, by its digest (E2.10, E2.13, principle 1).
 */
public record OpenContractUpdatePullRequest(TeamSpaceId teamSpaceId, ApiIdentity api, String previewed,
      Reviewer author) {
}
