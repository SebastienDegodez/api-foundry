package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Command: a person opens the pull request of the corrected version of an
 * audited contract, onto the repository and branch it was read from (E1.9,
 * E1.15, E2.4), as she previewed it: {@code previewed} is the digest of the
 * corrected text her preview showed.
 */
public record OpenContractCorrectionPullRequest(TeamSpaceId teamSpaceId, String contract, String previewed,
      Reviewer author) {
}
