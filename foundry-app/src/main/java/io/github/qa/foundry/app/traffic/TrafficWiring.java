package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.application.design.api.ListServedHosts;
import io.github.qa.foundry.application.design.api.ListServedHostsHandler;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.ServedHostNames;
import io.github.qa.foundry.application.design.command.ProposeTrafficExamplesHandler;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.PathDecisionJournal;
import io.github.qa.foundry.application.design.query.ListTrafficCandidatesHandler;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.design.query.BindTrafficFlowsHandler;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamTrafficMappings;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGenerationSettingsHandler;
import io.github.qa.foundry.domain.design.DrawSource;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.command.ForgetExpiredTrafficHandler;
import io.github.qa.foundry.application.traffic.command.ImportHarFileHandler;
import io.github.qa.foundry.application.traffic.command.IngestTracesHandler;
import io.github.qa.foundry.application.traffic.command.KeepQueuedTracesHandler;
import io.github.qa.foundry.application.traffic.port.ContractSourcesUnreachable;
import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.application.traffic.port.TrafficQueue;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.application.traffic.query.SummarizeTrafficReceptionHandler;
import io.github.qa.foundry.infrastructure.clock.SystemTrafficClock;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamFolder;
import io.github.qa.foundry.infrastructure.har.HarRecordings;
import io.github.qa.foundry.infrastructure.openapi.OpenApiServerHosts;
import io.github.qa.foundry.infrastructure.otlp.OtlpTraces;
import io.github.qa.foundry.infrastructure.persistence.traffic.InMemoryExchangeLog;
import io.github.qa.foundry.infrastructure.persistence.traffic.InMemoryTrafficQueue;
import io.github.qa.foundry.infrastructure.teamspace.ConfiguredTrafficTokens;
import io.github.qa.foundry.domain.traffic.QueueCapacity;
import io.github.qa.foundry.domain.traffic.ServedHosts;
import io.github.qa.foundry.domain.traffic.SpanCount;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.nio.file.Path;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the traffic reception (E2.1, E2.2, E2.3, E2.7): Traffic
 * observation's use cases wired to the administrator's token file, the teams'
 * {@code .foundry/config.yaml}, the OTLP readers of protobuf and JSON, the
 * bounded queue between reception and keeping and the exchange log, both kept
 * in the replica's memory; Test design's candidates wired to its open host
 * service {@code ListTeamContracts} and to the proposal's
 * {@code SubmitProposal}; the HAR import wired to the HAR reader, within the
 * bounds of {@link HarLimits}, and its port {@code ApiHosts} answered by Test
 * design's open host service {@code ListServedHosts} (E2.17).
 */
@Singleton
public class TrafficWiring {
   @Produces
   @Singleton
   TrafficTokens trafficTokens(@ConfigProperty(name = "foundry.traffic.tokens-path") Optional<Path> file) {
      return ConfiguredTrafficTokens.read(file);
   }

   @Produces
   @Singleton
   TeamTrafficSettings teamTrafficSettings(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamFolder(directory);
   }

   @Produces
   @Singleton
   ExchangeLog exchangeLog(@ConfigProperty(name = "foundry.traffic.receptions-per-team-space") int receptions,
         @ConfigProperty(name = "foundry.traffic.characters-per-team-space") long characters,
         @ConfigProperty(name = "foundry.traffic.characters-all-team-spaces") long allCharacters) {
      return new InMemoryExchangeLog(receptions, characters, allCharacters);
   }

   @Produces
   @Singleton
   TrafficClock trafficClock() {
      return new SystemTrafficClock();
   }

   @Produces
   @Singleton
   ForgetExpiredTrafficHandler forgetExpiredTraffic(TeamTrafficSettings settings, ExchangeLog log, TrafficClock clock) {
      return new ForgetExpiredTrafficHandler(settings, log, clock);
   }

   /**
    * The queue between reception and keeping, of
    * {@code foundry.traffic.queue-spans} spans: built when the receiver starts, a
    * capacity below 1 stops the start, naming the setting.
    */
   @Produces
   @Singleton
   TrafficQueue trafficQueue(@ConfigProperty(name = "foundry.traffic.queue-spans") int spans) {
      if (spans < 1) {
         throw new IllegalArgumentException(
               "foundry.traffic.queue-spans (FOUNDRY_TRAFFIC_QUEUE_SPANS) must be at least 1 span, not " + spans);
      }
      return new InMemoryTrafficQueue(new QueueCapacity(new SpanCount(spans)));
   }

   @Produces
   @Singleton
   IngestTracesHandler ingestTraces(TrafficTokens tokens, TeamTrafficSettings settings, TrafficQueue queue) {
      return new IngestTracesHandler(tokens, settings, new OtlpTraces(), queue);
   }

   @Produces
   @Singleton
   KeepQueuedTracesHandler keepQueuedTraces(TrafficQueue queue, TeamTrafficSettings settings, ExchangeLog log,
         TrafficClock clock) {
      return new KeepQueuedTracesHandler(queue, settings, log, clock);
   }

   @Produces
   @Singleton
   ListObservedExchangesHandler listObservedExchanges(ExchangeLog log, TeamTrafficSettings settings,
         TrafficClock clock) {
      return new ListObservedExchangesHandler(log, settings, clock);
   }

   @Produces
   @Singleton
   SummarizeTrafficReceptionHandler summarizeTrafficReception(ExchangeLog log, TeamTrafficSettings settings,
         TrafficTokens tokens, TrafficClock clock) {
      return new SummarizeTrafficReceptionHandler(log, settings, tokens, clock);
   }

   @Produces
   @Singleton
   TrafficCandidates trafficCandidates(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathDecisionJournal pathDecisions) {
      return new TrafficCandidates(flows, observedExchanges, pathDecisions);
   }

   /** The correspondences each team space binds its flows by (E2.4). */
   @Produces
   @Singleton
   TrafficFlows trafficFlows(ListTeamContractsHandler teamContracts, ContractReader contractReader,
         MicrocksContracts microcks, TeamTrafficMappings mappings) {
      return new TrafficFlows(teamContracts, contractReader, microcks, new RetrieveTrafficMappingsHandler(mappings));
   }

   @Produces
   @Singleton
   BindTrafficFlowsHandler bindTrafficFlows(TrafficFlows flows, ListObservedExchangesHandler observedExchanges) {
      return new BindTrafficFlowsHandler(flows, observedExchanges);
   }

   @Produces
   @Singleton
   ListTrafficCandidatesHandler listTrafficCandidates(TrafficCandidates candidates) {
      return new ListTrafficCandidatesHandler(candidates);
   }

   @Produces
   @Singleton
   ProposeTrafficExamplesHandler proposeTrafficExamples(TrafficCandidates candidates, ApiExamplesWriter writer,
         SubmitProposalHandler submitProposal, RetrieveGenerationSettingsHandler retrieveSettings, DrawSource draws) {
      return new ProposeTrafficExamplesHandler(candidates, writer, submitProposal, retrieveSettings, draws);
   }

   @Produces
   @Singleton
   ListServedHostsHandler listServedHosts(ListTeamContractsHandler teamContracts) {
      return new ListServedHostsHandler(teamContracts, new OpenApiServerHosts());
   }

   @Produces
   @Singleton
   ImportHarFileHandler importHarFile(HarLimits limits, ListServedHostsHandler servedHosts,
         TeamTrafficSettings settings, ExchangeLog log, TrafficClock clock) {
      return new ImportHarFileHandler(new HarRecordings(limits.maxEntries(), limits.maxBodyCharacters()),
            teamSpace -> servedHosts(servedHosts.handle(new ListServedHosts(teamSpace))), settings, log, clock);
   }

   /**
    * Translates Test design's answer into Traffic observation's: the hosts, or the
    * refusal of a source that did not answer, with the query parameters the
    * contracts declare as API keys.
    */
   static ServedHosts servedHosts(ServedHostNames names) {
      if (!names.unreached().isEmpty()) {
         throw new ContractSourcesUnreachable(names.unreached());
      }
      return ServedHosts.named(names.hosts(), names.queryKeys());
   }
}
