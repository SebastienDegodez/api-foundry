package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The pull requests each team space opened to correct or update a contract, an
 * append-only log (E1.13, PRD §11 Audit). Additions only: a reader ignores what
 * it does not know.
 */
public interface ContractChangeJournal {
   /** Keeps this delivery in the team space's journal. */
   void record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered);

   /**
    * The deliveries the team space's journal holds, in the order they were kept.
    */
   List<ContractChangeDelivered> deliveries(TeamSpaceId teamSpaceId);
}
