package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ListTeamContracts;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.TeamContract;
import io.github.qa.foundry.application.design.api.TeamContracts;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.CallTarget;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.MediaType;
import io.github.qa.foundry.domain.design.ObservedBody;
import io.github.qa.foundry.domain.design.ObservedCall;
import io.github.qa.foundry.domain.design.ObservedCalls;
import io.github.qa.foundry.domain.design.ObservedInput;
import io.github.qa.foundry.domain.design.ObservedRequest;
import io.github.qa.foundry.domain.design.ObservedResponse;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Test design's side of the Customer/Supplier relationship with Traffic
 * observation (E2.3): the exchanges a team space keeps, read through
 * {@code ListObservedExchanges} and translated into Test design's own
 * {@link ObservedCall} values, become the candidate examples of each contract
 * of the team space ({@code ListTeamContracts}) whose operations they match. An
 * API its repository holds is read from there first; a contract Foundry cannot
 * read is left out. Reads only.
 */
public final class TrafficCandidates {
   private static final String CONTENT_TYPE = "content-type";
   private static final MediaType JSON = new MediaType("application/json");

   private final ListTeamContractsHandler teamContracts;
   private final ContractReader contractReader;
   private final ListObservedExchangesHandler observedExchanges;

   public TrafficCandidates(ListTeamContractsHandler teamContracts, ContractReader contractReader,
         ListObservedExchangesHandler observedExchanges) {
      this.teamContracts = teamContracts;
      this.contractReader = contractReader;
      this.observedExchanges = observedExchanges;
   }

   /**
    * The candidates of every API of the team space that some exchange matches, in
    * the order of its contracts, and the sources that did not answer.
    */
   public TrafficCandidateList of(TeamSpaceId teamSpaceId) {
      ObservedCalls calls = new ObservedCalls(observedExchanges.handle(new ListObservedExchanges(teamSpaceId)).stream()
            .map(TrafficCandidates::call).toList());
      TeamContracts contracts = teamContracts.handle(new ListTeamContracts(teamSpaceId));
      Map<ApiIdentity, ApiTrafficCandidates> byApi = new LinkedHashMap<>();
      contracts.contracts().stream()
            .sorted(Comparator.comparing(contract -> !ApiTrafficCandidates.GIT.equals(contract.source())))
            .flatMap(contract -> read(contract).stream())
            .map(read -> new ApiTrafficCandidates(read.api(), read.source(), read.document(),
                  calls.candidatesFor(read.contract())))
            .forEach(candidates -> byApi.putIfAbsent(candidates.api(), candidates));
      return new TrafficCandidateList(
            byApi.values().stream().filter(candidates -> candidates.examples().stream().findAny().isPresent()).toList(),
            contracts.unreached());
   }

   private Optional<ReadContract> read(TeamContract contract) {
      ContractDocument document = new ContractDocument(contract.artifact(), contract.content());
      try {
         RestContract rest = contractReader.read(document);
         return Optional.of(new ReadContract(rest.api(), contract.source(), document, rest));
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   private static ObservedCall call(ObservedExchange exchange) {
      return new ObservedCall(
            new ObservedRequest(new CallTarget(exchange.method(), exchange.path()),
                  new ObservedInput(exchange.query().orElse(""),
                        body(exchange.requestBody(), exchange.requestHeaders()))),
            new ObservedResponse(String.valueOf(exchange.status()),
                  body(exchange.responseBody(), exchange.responseHeaders())));
   }

   private static Optional<ObservedBody> body(Optional<String> content, Map<String, String> headers) {
      MediaType type = Optional.ofNullable(headers.get(CONTENT_TYPE)).map(TrafficCandidates::mediaType).orElse(JSON);
      return content.map(text -> new ObservedBody(text, type));
   }

   private static MediaType mediaType(String header) {
      return new MediaType(Stream.of(header.split(";")).findFirst().orElse(header).strip());
   }

   private record ReadContract(ApiIdentity api, String source, ContractDocument document, RestContract contract) {
   }
}
