package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: download the examples archive of an approved proposal (E1.5). */
public record DownloadExamplesArchive(ProposalId proposalId, TeamSpaceId teamSpaceId) {
}
