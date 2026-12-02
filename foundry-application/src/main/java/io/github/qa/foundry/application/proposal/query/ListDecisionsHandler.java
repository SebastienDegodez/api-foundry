package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.DecisionJournal;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.List;

/** Handles {@link ListDecisions}. */
public final class ListDecisionsHandler {
   public ListDecisionsHandler(DecisionJournal journal, ProposalRepository proposals) {
   }

   public DecisionHistory handle(ListDecisions query) {
      return new DecisionHistory(List.of());
   }
}
