package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.AutomaticMerges;
import io.github.qa.foundry.application.proposal.port.TeamAcceptanceRules;
import io.github.qa.foundry.domain.proposal.AutomaticMerge;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.Optional;

/**
 * Handles {@link RetrieveAutomaticMerge}: the proposal is found first, in its
 * team space only, else {@link ProposalNotFound} (P-I4); then whether the team
 * allows automatic merge, read again from its settings, and the merge of its
 * pull request, if Foundry took it (E4.3).
 */
public final class RetrieveAutomaticMergeHandler {
   private final ProposalRepository proposals;
   private final AutomaticMerges merges;
   private final TeamAcceptanceRules rules;

   public RetrieveAutomaticMergeHandler(ProposalRepository proposals, AutomaticMerges merges,
         TeamAcceptanceRules rules) {
      this.proposals = proposals;
      this.merges = merges;
      this.rules = rules;
   }

   public AutomaticMergeReview handle(RetrieveAutomaticMerge query) {
      proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId()));
      Optional<AutomaticMerge> merge = merges.find(query.proposalId(), query.teamSpaceId());
      return new AutomaticMergeReview(rules.of(query.teamSpaceId()).allowsMerge(),
            merge.map(AutomaticMerge::pullRequest), merge.map(AutomaticMerge::status));
   }
}
