package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command of the open host service: submit a proposal for human decision, with
 * what the submitting context could not cover, the notices of its producer
 * (E1.2, E1.5, E1.10) and its notes about the whole proposal (story #55).
 */
public record SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion,
      String fileStem, List<SubmittedFile> files, List<ReviewItemDraft> items, List<CoverageGapDraft> uncovered,
      List<SubmittedNotice> notices, List<ProposalNoteDraft> notes) {
   public SubmitProposal {
      notes = List.copyOf(notes);
   }

   /** A submission that covers everything it was asked and reports nothing. */
   public SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion, String fileStem,
         List<SubmittedFile> files, List<ReviewItemDraft> items) {
      this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, List.of(), List.of(), List.of());
   }

   /**
    * A submission whose producer reports nothing about the proposal as a whole.
    */
   public SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion, String fileStem,
         List<SubmittedFile> files, List<ReviewItemDraft> items, List<CoverageGapDraft> uncovered,
         List<SubmittedNotice> notices) {
      this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, uncovered, notices, List.of());
   }
}
