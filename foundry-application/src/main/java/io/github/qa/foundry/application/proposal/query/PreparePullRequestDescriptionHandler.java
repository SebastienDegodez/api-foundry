package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link PreparePullRequestDescription}: the description of the
 * proposal's pull request in its team space's language, or
 * {@link ProposalNotFound}.
 */
public final class PreparePullRequestDescriptionHandler {
   private final ProposalRepository proposals;
   private final PullRequestLanguages languages;

   public PreparePullRequestDescriptionHandler(ProposalRepository proposals, PullRequestLanguages languages) {
      this.proposals = proposals;
      this.languages = languages;
   }

   public PullRequestDescription handle(PreparePullRequestDescription query) {
      PullRequestDescriptionBuilder description = new PullRequestDescriptionBuilder();
      proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).describeTo(description);
      return description.build(languages.of(query.teamSpaceId()));
   }
}
