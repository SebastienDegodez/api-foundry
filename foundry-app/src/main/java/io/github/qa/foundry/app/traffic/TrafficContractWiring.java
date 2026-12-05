package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.proposal.port.PreviewedTrafficContracts;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficContractHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficContractHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamDictionariesHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.infrastructure.persistence.proposal.InMemoryPreviewedTrafficContracts;
import io.github.qa.foundry.infrastructure.yaml.YamlGeneratedDocuments;
import jakarta.enterprise.inject.Produces;
import java.time.Clock;
import java.time.Duration;
import jakarta.inject.Singleton;

/**
 * Composition root of the contract consolidated from traffic (E2.4): Test
 * design's {@code ConsolidateTrafficContract} wired to the exchanges, the
 * binding of the flows, the path patterns and the YAML writer; Proposal and
 * decision's preview and download wired to it, to the checks of E1.10 and to
 * the previews kept for their download.
 */
@Singleton
public class TrafficContractWiring {
   @Produces
   @Singleton
   GeneratedDocumentWriter generatedDocumentWriter() {
      return new YamlGeneratedDocuments();
   }

   @Produces
   @Singleton
   ConsolidateTrafficContractHandler consolidateTrafficContract(TrafficFlows flows,
         ListObservedExchangesHandler observedExchanges, ListTeamContractsHandler teamContracts,
         ContractReader contractReader, TeamFolder teamFolder, PathDecisionJournal journal,
         GeneratedDocumentWriter writer) {
      return new ConsolidateTrafficContractHandler(flows, observedExchanges, new PathPatterns(teamContracts,
            contractReader, observedExchanges, new RetrieveTeamDictionariesHandler(teamFolder), journal), writer);
   }

   /**
    * The previews kept for their download: 15 minutes, the 10 latest of a team
    * space, 16 Mi characters of documents for all of them: 16 to 32 MiB of the 384
    * MiB heap (one or two bytes a character), beside the 32 Mi characters of
    * received traffic.
    */
   @Produces
   @Singleton
   PreviewedTrafficContracts previewedTrafficContracts() {
      return new InMemoryPreviewedTrafficContracts(Clock.systemUTC(), Duration.ofMinutes(15), 10, 16L * 1024 * 1024);
   }

   @Produces
   @Singleton
   PreviewTrafficContractHandler previewTrafficContract(ConsolidateTrafficContractHandler consolidate,
         DeliveryChecks checks, PreviewedTrafficContracts previews) {
      return new PreviewTrafficContractHandler(consolidate, checks, previews);
   }

   @Produces
   @Singleton
   DownloadTrafficContractHandler downloadTrafficContract(PreviewedTrafficContracts previews, DeliveryChecks checks) {
      return new DownloadTrafficContractHandler(previews, checks);
   }
}
