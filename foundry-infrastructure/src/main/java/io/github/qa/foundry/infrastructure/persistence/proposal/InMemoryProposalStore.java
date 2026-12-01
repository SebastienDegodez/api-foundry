package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Map;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Proposals kept in memory: no acceptance criterion of story #23 asks a
 * proposal to survive a restart. A proposal is found only in its own team space
 * (P-I4).
 */
public final class InMemoryProposalStore implements ProposalRepository {
   private final Map<ProposalId, Proposal> proposals = new ConcurrentHashMap<>();

   @Override
   public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
      return Optional.ofNullable(proposals.get(id)).filter(proposal -> proposal.teamSpaceId().equals(teamSpaceId));
   }

   @Override
   public void save(Proposal proposal) {
      proposals.put(proposal.id(), proposal);
   }
}
