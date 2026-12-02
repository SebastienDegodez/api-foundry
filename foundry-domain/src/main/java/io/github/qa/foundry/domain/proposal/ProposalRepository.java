package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

/** Loads and saves a proposal within its team space (P-I4). */
public interface ProposalRepository {
   Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId);

   void save(Proposal proposal);

   /** Every proposal of that team space, and none of another (P-I4). */
   List<Proposal> allIn(TeamSpaceId teamSpaceId);
}
