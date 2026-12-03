package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.Reviewer;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the pull request the corrected version of an audited contract would
 * open (E1.9, E1.15); nothing is written.
 */
public record PreviewContractCorrection(TeamSpaceId teamSpaceId, String contract, Reviewer author) {
}
