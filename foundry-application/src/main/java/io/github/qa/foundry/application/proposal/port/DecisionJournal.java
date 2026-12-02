package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.ProposalItemDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The decision journal of each team space, an append-only log (E1.13, PRD §11
 * Audit). Additions only: a reader ignores what it does not know.
 */
public interface DecisionJournal {
   /** Keeps this decision in the team space's journal. */
   void record(TeamSpaceId teamSpaceId, ProposalItemDecided decided);

   /**
    * The decisions the team space's journal holds, in the order they were kept.
    */
   List<ProposalItemDecided> decisions(TeamSpaceId teamSpaceId);
}
