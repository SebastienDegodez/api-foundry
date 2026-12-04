package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.ConsolidatedContract.ConsolidatedOperationView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.InferredFieldView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.PatternToConfirmView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.TypeCountView;
import io.github.qa.foundry.application.design.api.ConsolidatedContract.UnreadView;
import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.application.design.query.PathPatterns;
import io.github.qa.foundry.application.design.query.TrafficCandidates;
import io.github.qa.foundry.application.design.query.TrafficFlows;
import io.github.qa.foundry.application.traffic.api.CredentialParameters;
import io.github.qa.foundry.application.traffic.api.ListObservedExchanges;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.application.traffic.api.ObservedExchange;
import io.github.qa.foundry.domain.design.ConsolidatedDocument;
import io.github.qa.foundry.domain.design.ConsolidatedOperation;
import io.github.qa.foundry.domain.design.DecidedPattern;
import io.github.qa.foundry.domain.design.FlowName;
import io.github.qa.foundry.domain.design.HiddenParameters;
import io.github.qa.foundry.domain.design.InferredField;
import io.github.qa.foundry.domain.design.ObservedPath;
import io.github.qa.foundry.domain.design.PathNamingV1;
import io.github.qa.foundry.domain.design.PatternedCall;
import io.github.qa.foundry.domain.design.SchemaInferenceV1;
import io.github.qa.foundry.domain.design.TrafficConsolidation;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.function.Function;

/**
 * Handles {@link ConsolidateTrafficContract} (E2.4, PRD §8): the exchanges of
 * one flow of the team space ({@code ListObservedExchanges}, the service names
 * read as one by their key), each with the pattern its path takes in the
 * Sources screen ({@link PathPatterns}), consolidated into an OpenAPI 3.1
 * document by {@code schema.inference v1}, written by the
 * {@link GeneratedDocumentWriter}; with a cut-off, only the first calls of the
 * flow, those a preview read. A flow a rule binds to one of the team's own or
 * common contracts has a contract ({@link TrafficFlowBound}); a flow the team
 * space never observed is {@link TrafficFlowNotFound}, another team's traffic
 * never read (§11 Isolation). Reads only.
 */
public final class ConsolidateTrafficContractHandler {
   private static final List<String> ALGORITHMS = List.of(SchemaInferenceV1.REFERENCE.text(),
         PathNamingV1.REFERENCE.text());

   private final TrafficFlows flows;
   private final ListObservedExchangesHandler observedExchanges;
   private final PathPatterns patterns;
   private final GeneratedDocumentWriter writer;

   public ConsolidateTrafficContractHandler(TrafficFlows flows, ListObservedExchangesHandler observedExchanges,
         PathPatterns patterns, GeneratedDocumentWriter writer) {
      this.flows = flows;
      this.observedExchanges = observedExchanges;
      this.patterns = patterns;
      this.writer = writer;
   }

   public ConsolidatedContract handle(ConsolidateTrafficContract query) {
      TeamSpaceId teamSpaceId = query.teamSpaceId();
      FlowName flow = new FlowName(query.flow().strip());
      List<ObservedExchange> exchanges = observedExchanges
            .handle(new ListObservedExchanges(teamSpaceId)).stream().filter(exchange -> exchange.service()
                  .map(service -> new FlowName(service).key().equals(flow.key())).orElse(false))
            .limit(query.until().orElse(Integer.MAX_VALUE)).toList();
      if (exchanges.isEmpty()) {
         throw new TrafficFlowNotFound(query.flow());
      }
      flows.bindingOf(teamSpaceId, flow).ifPresent(api -> {
         throw new TrafficFlowBound(query.flow(), api);
      });
      Function<ObservedPath, DecidedPattern> decided = patterns.decided(teamSpaceId);
      ConsolidatedDocument consolidated = new TrafficConsolidation(exchanges.getFirst().service().orElseThrow(),
            new HiddenParameters(CredentialParameters.names())).consolidate(
                  exchanges.stream().map(exchange -> new PatternedCall(decided.apply(new ObservedPath(exchange.path())),
                        TrafficCandidates.call(exchange))).toList());
      return new ConsolidatedContract(flow.key(), ALGORITHMS,
            consolidated.report().operations().stream().map(ConsolidateTrafficContractHandler::view).toList(),
            consolidated.report().pending().toConfirm().stream()
                  .map(pattern -> new PatternToConfirmView(pattern.operation().method(),
                        pattern.operation().pattern().text(), pattern.calls()))
                  .toList(),
            consolidated.report().pending().leftOut(),
            consolidated.report().omissions().made().entrySet().stream()
                  .map(omission -> new UnreadView(omission.getKey().code(), omission.getValue())).toList(),
            exchanges.size(), writer.write(consolidated.document()));
   }

   private static ConsolidatedOperationView view(ConsolidatedOperation operation) {
      return new ConsolidatedOperationView(operation.operation().method(), operation.operation().pattern().text(),
            operation.count(), operation.fields().stream().map(ConsolidateTrafficContractHandler::view).toList());
   }

   private static InferredFieldView view(InferredField field) {
      return new InferredFieldView(field.at().place(), field.at().path(), field.observation().presence().required(),
            field.observation().presence().present(), field.observation().presence().of(),
            field.observation().shares().shares().stream()
                  .map(share -> new TypeCountView(share.kind().type(), share.count())).toList(),
            field.observation().shares().conflict());
   }
}
