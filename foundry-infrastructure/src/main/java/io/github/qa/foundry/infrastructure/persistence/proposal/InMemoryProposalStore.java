package io.github.qa.foundry.infrastructure.persistence.proposal;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * Proposals kept in memory: no acceptance criterion of story #23 asks a
 * proposal to survive a restart. A proposal is found only in its own team space
 * (P-I4).
 */
public final class InMemoryProposalStore implements ProposalRepository {
   private final List<Proposal> proposals = new ArrayList<>();

   @Override
   public synchronized Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
      return proposals.stream().filter(proposal -> proposal.isIdentifiedBy(id, teamSpaceId)).findFirst();
   }

   @Override
   public synchronized void save(Proposal proposal) {
      proposals.removeIf(stored -> stored.sharesIdentityWith(proposal));
      proposals.add(proposal);
   }

   @Override
   public synchronized List<Proposal> allIn(TeamSpaceId teamSpaceId) {
      return proposals.stream().filter(proposal -> proposal.belongsTo(teamSpaceId)).toList();
   }
}
