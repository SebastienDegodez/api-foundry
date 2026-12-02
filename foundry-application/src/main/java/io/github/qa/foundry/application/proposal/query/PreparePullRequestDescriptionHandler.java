package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/** Handles {@link PreparePullRequestDescription}. */
public final class PreparePullRequestDescriptionHandler {
   private final ProposalRepository proposals;
   private final PullRequestLanguages languages;

   public PreparePullRequestDescriptionHandler(ProposalRepository proposals, PullRequestLanguages languages) {
      this.proposals = proposals;
      this.languages = languages;
   }

   public PullRequestDescription handle(PreparePullRequestDescription query) {
      return null;
   }
}
