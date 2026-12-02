package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command of the open host service: submit a proposal for human decision (E1.5,
 * E1.10), with the notices of its producer (E1.2).
 */
public record SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion,
      String fileStem, List<SubmittedFile> files, List<ReviewItemDraft> items, List<SubmittedNotice> notices) {
}
