package io.github.qa.foundry.application.feature.nominalexamples;

import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * In-memory proposal store of the acceptance tests (internal gateway, in-memory
 * by policy).
 */
public final class InMemoryProposalRepository implements ProposalRepository {
   private final List<Proposal> proposals = new ArrayList<>();

   @Override
   public Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId) {
      return proposals.stream().filter(proposal -> proposal.isIdentifiedBy(id, teamSpaceId)).findFirst();
   }

   @Override
   public void save(Proposal proposal) {
      proposals.removeIf(stored -> stored.sharesIdentityWith(proposal));
      proposals.add(proposal);
   }

   @Override
   public List<Proposal> allIn(TeamSpaceId teamSpaceId) {
      return proposals.stream().filter(proposal -> proposal.belongsTo(teamSpaceId)).toList();
   }
}
