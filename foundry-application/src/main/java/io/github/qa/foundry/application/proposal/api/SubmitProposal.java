package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command of the open host service: submit a proposal for human decision (E1.5,
 * E1.10).
 */
public record SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion,
      String fileStem, List<SubmittedFile> files, List<ReviewItemDraft> items, List<ProposalNoteDraft> notes) {
   public SubmitProposal {
      notes = List.copyOf(notes);
   }

   /** A submission whose producer reports nothing about the whole proposal. */
   public SubmitProposal(String proposalId, TeamSpaceId teamSpaceId, String apiName, String apiVersion, String fileStem,
         List<SubmittedFile> files, List<ReviewItemDraft> items) {
      this(proposalId, teamSpaceId, apiName, apiVersion, fileStem, files, items, List.of());
   }
}
