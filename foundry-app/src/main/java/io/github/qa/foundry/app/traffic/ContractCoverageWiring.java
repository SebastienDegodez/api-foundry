package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.MeasureContractCoverageHandler;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.RetrieveObservationWindowHandler;
import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.infrastructure.openapi.OpenApiServerHosts;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the coverage of the contracts by their traffic (E2.18):
 * Test design's {@code MeasureContractCoverage} wired to the exchanges, the
 * binding of the flows, the path patterns and decisions, and Traffic
 * observation's window (the team's retention, cut to what its log kept
 * complete) and the API keys the contracts declare.
 */
@Singleton
public class ContractCoverageWiring {
   @Produces
   @Singleton
   RetrieveObservationWindowHandler retrieveObservationWindow(TeamTrafficSettings settings, ExchangeLog log,
         TrafficClock clock) {
      return new RetrieveObservationWindowHandler(settings, log, clock);
   }

   @Produces
   @Singleton
   MeasureContractCoverageHandler measureContractCoverage(TrafficFlows flows,
         ListObservedExchangesHandler observedExchanges, ListTeamContractsHandler teamContracts,
         ContractReader contractReader, TeamFolder teamFolder, PathDecisionJournal journal,
         RetrieveObservationWindowHandler window) {
      return new MeasureContractCoverageHandler(flows, observedExchanges, new PathPatterns(teamContracts,
            contractReader, observedExchanges, new RetrieveTeamDictionariesHandler(teamFolder), journal), journal,
            window, new OpenApiServerHosts());
   }
}
