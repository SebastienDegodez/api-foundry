package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command of the open host service: submit a proposal for human decision, with
 * what the submitting context could not cover and the notices of its producer
 * (E1.2, E1.5, E1.10).
 */
public record SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion,
      String fileStem, List<SubmittedFile> files, List<ReviewItemDraft> items, List<CoverageGapDraft> uncovered,
      List<SubmittedNotice> notices) {
   /** A submission that covers everything it was asked and reports nothing. */
   public SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion, String fileStem,
         List<SubmittedFile> files, List<ReviewItemDraft> items) {
      this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, List.of(), List.of());
   }
}
