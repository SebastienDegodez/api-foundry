package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link PreparePullRequestDescription}: the description of the
 * proposal's pull request in its team space's language, or
 * {@link ProposalNotFound}.
 */
public final class PreparePullRequestDescriptionHandler {
   private final ProposalRepository proposals;
   private final PullRequestDescriptions descriptions;

   public PreparePullRequestDescriptionHandler(ProposalRepository proposals, PullRequestDescriptions descriptions) {
      this.proposals = proposals;
      this.descriptions = descriptions;
   }

   public PullRequestDescription handle(PreparePullRequestDescription query) {
      return descriptions.describe(proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())), query.teamSpaceId());
   }
}
