package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/** Loads and saves a proposal within its team space (P-I4). */
public interface ProposalRepository {
   Optional<Proposal> find(ProposalId id, TeamSpaceId teamSpaceId);

   void save(Proposal proposal);
}
