package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.AutomaticMerge;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;

/**
 * The automatic merges of the instance (E4.3): the one of a proposal of a team
 * space, and every one still awaiting the forge. Kept as the proposals are.
 */
public interface AutomaticMerges {
   void save(AutomaticMerge merge);

   Optional<AutomaticMerge> find(ProposalId proposal, TeamSpaceId teamSpace);

   List<AutomaticMerge> awaiting();
}
