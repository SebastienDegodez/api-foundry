package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.query.DictionaryProposalList.ProposedValue;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValuesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.design.ObservedValueNotFound;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/** Handles {@link ListDictionaryProposals} (E4.7). */
public final class ListDictionaryProposalsHandler {
   public ListDictionaryProposalsHandler(ListObservedExchangesHandler exchanges,
         RetrieveTeamDictionariesHandler dictionaries, RetrieveDiscardedValuesHandler discarded) {
   }

   public DictionaryProposalList handle(ListDictionaryProposals query) {
      return new DictionaryProposalList(List.of(), 2);
   }

   public ProposedValue proposed(TeamSpaceId teamSpaceId, String field, String value) {
      throw new ObservedValueNotFound(field, value);
   }
}
