package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ContractChangeJournal;
import java.util.Comparator;

/**
 * Handles {@link ListContractChanges}: what the team space's own journal holds,
 * most recent first, by the time each was opened and not by the order the
 * journal kept them in (§11 Isolation). It changes nothing.
 */
public final class ListContractChangesHandler {
   private final ContractChangeJournal journal;

   public ListContractChangesHandler(ContractChangeJournal journal) {
      this.journal = journal;
   }

   public ContractChangeHistory handle(ListContractChanges query) {
      return new ContractChangeHistory(journal
            .deliveries(query.teamSpaceId()).stream().sorted(Comparator
                  .comparing((delivered) -> delivered.delivered().stamp().decidedAt(), Comparator.reverseOrder()))
            .toList());
   }
}
