package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.command.ConfirmPathPatternHandler;
import io.github.qa.foundry.application.design.command.CorrectPathPatternHandler;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.PathDecisionClock;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListPathPatternsHandler;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.infrastructure.persistence.design.FilePathDecisionJournal;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.nio.file.Path;
import java.time.Clock;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the path patterns (E2.8, E2.12): Test design's
 * {@code path.naming v1} over the exchanges of Traffic observation's open host
 * service, the team's contracts and its dictionaries (Team context's
 * {@code RetrieveTeamDictionaries}), and the path decisions journal, one file
 * per team space under {@code foundry.decisions.directory}, beside the decision
 * journal of the proposals.
 */
@Singleton
public class PathPatternWiring {
   @Produces
   @Singleton
   PathDecisionJournal pathDecisionJournal(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FilePathDecisionJournal(directory);
   }

   @Produces
   @Singleton
   PathDecisionClock pathDecisionClock() {
      return Clock.systemUTC()::instant;
   }

   @Produces
   @Singleton
   ListPathPatternsHandler listPathPatterns(ListTeamContractsHandler teamContracts, ContractReader contractReader,
         ListObservedExchangesHandler observedExchanges, TeamFolder teamFolder, PathDecisionJournal journal) {
      return new ListPathPatternsHandler(new PathPatterns(teamContracts, contractReader, observedExchanges,
            new RetrieveTeamDictionariesHandler(teamFolder), journal));
   }

   @Produces
   @Singleton
   ConfirmPathPatternHandler confirmPathPattern(ListPathPatternsHandler patterns, PathDecisionJournal journal,
         PathDecisionClock clock) {
      return new ConfirmPathPatternHandler(patterns, journal, clock);
   }

   @Produces
   @Singleton
   CorrectPathPatternHandler correctPathPattern(ListPathPatternsHandler patterns, PathDecisionJournal journal,
         PathDecisionClock clock) {
      return new CorrectPathPatternHandler(patterns, journal, clock);
   }
}
