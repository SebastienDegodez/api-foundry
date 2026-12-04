package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.command.DiscardObservedValueHandler;
import io.github.qa.foundry.application.design.query.ListDictionaryProposalsHandler;
import io.github.qa.foundry.application.teamcontext.api.DiscardTeamValueHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDiscardedValuesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the values observed in traffic proposed to the
 * dictionaries (E4.7): Test design's proposals wired to the exchanges Traffic
 * observation publishes, the team's dictionaries and the discards of the team
 * memory journal.
 */
@Singleton
public class DictionaryValuesWiring {
   @Produces
   @Singleton
   ListDictionaryProposalsHandler listDictionaryProposals(ListObservedExchangesHandler observedExchanges,
         TeamFolder teamFolder, MemoryJournal memory) {
      return new ListDictionaryProposalsHandler(observedExchanges, new RetrieveTeamDictionariesHandler(teamFolder),
            new RetrieveDiscardedValuesHandler(memory));
   }

   @Produces
   @Singleton
   DiscardObservedValueHandler discardObservedValue(ListDictionaryProposalsHandler proposals, MemoryJournal memory) {
      return new DiscardObservedValueHandler(proposals, new DiscardTeamValueHandler(memory));
   }
}
