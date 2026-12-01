package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

/**
 * In-memory proposal store of the acceptance tests (internal gateway, in-memory
 * by policy).
 */
final class InMemoryProposalRepository implements ProposalRepository {
   private final Map<ProposalId, Proposal> proposals = new HashMap<>();

   @Override
   public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(proposals.get(id)).filter(proposal -> teamSpaceId.equals(proposal.teamSpaceId()));
   }

   @Override
   public void save(Proposal proposal) {
      proposals.put(proposal.id(), proposal);
   }
}
