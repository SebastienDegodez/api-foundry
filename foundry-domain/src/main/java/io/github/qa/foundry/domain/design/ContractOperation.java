package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Collection;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * One operation of a REST contract: its key and what it exchanges, its request
 * and every response it declares.
 */
public record ContractOperation(OperationKey operation, OperationSpec specification) {
   static final int MOST_STATES = 100;
   private static final Pattern PATH_PARAMETER = Pattern.compile("\\{([^}]+)}");
   private static final String READ = "GET ";

   /**
    * The {@code nominal} example of the operation: its request's values and its
    * first declared success response, each value resolved in the order of PRD §9
    * and traced to its origin; none without a success response.
    */
   public Optional<Example> nominalExample(ValueResolution resolution) {
      ExampleLabel label = ExampleLabel.of(Technique.NOMINAL);
      ExampleKey key = new ExampleKey(operation, ExampleName.of(label));
      ExampleValues values = new ExampleValues(operation, resolution);
      return specification.nominalExchange(values).map(exchange -> new Example(key, label, exchange, values.traces()));
   }

   /**
    * The examples of its declared error responses and their negatives, their
    * values resolved in the order of PRD §9; none when it declares no error
    * response (E1.2, E1.17).
    */
   public Stream<Example> errorExamples(ValueResolution resolution) {
      return specification.errorExamples(new ExampleContext(operation, resolution), pathParameters());
   }

   /** What the design reports about it: no declared error response (E1.2). */
   Optional<DesignNotice> notice() {
      return specification.declaresError()
            ? Optional.empty()
            : Optional.of(new DesignNotice(operation, DesignNoticeReason.NO_DECLARED_ERROR_RESPONSE));
   }

   /**
    * What the techniques designed for it, less any example whose request asks for
    * a stream it does not describe, followed by the {@code StreamingNotDescribed}
    * notice when it offers such a stream (E1.4).
    */
   ExampleDesign withoutUndescribedStream(ExampleDesign design) {
      return design.keeping(this::admits)
            .plus(new ExampleDesign(new ExampleSet(List.of()), List.of(),
                  Optional.of(new DesignNotice(operation, DesignNoticeReason.STREAMING_NOT_DESCRIBED))
                        .filter(notice -> specification.streamNotDescribed()).stream().toList()));
   }

   /**
    * Whether an example a technique designed for it may be kept: not when its
    * request asks for a stream the operation does not describe (E1.4).
    */
   private boolean admits(Example example) {
      return !(specification.streamNotDescribed() && example.request().asksForStream());
   }

   /**
    * The example of a designed value of one field, labelled and named after it,
    * the value traced to the label's technique, its other values resolved in the
    * order of PRD §9; none when the operation declares no response for it.
    */
   Optional<Example> exampleWith(ExampleLabel label, RequestField field, DesignedValue value,
         ValueResolution resolution) {
      ExampleKey key = new ExampleKey(operation, ExampleName.of(label, field.path(), value.caseName()));
      ExampleValues values = new ExampleValues(operation, resolution);
      return specification.exchangeWith(field, value, value.setBy(label), values)
            .map(exchange -> new Example(key, label, exchange, values.traces()));
   }

   /**
    * One example per state of the resource it reads (E3.5, §8): for a {@code GET}
    * whose first success body has a top-level enumerated state field
    * ({@link StateField#names}), the nominal example with that field set to each
    * enumerated value, at most {@value #MOST_STATES}, traced to the label's
    * technique and named {@code <algorithm> <field> <state>}, a value the
    * enumeration repeats once; none otherwise.
    */
   Stream<Example> stateExamples(ExampleLabel label, ValueResolution resolution) {
      return specification.stateField().filter(field -> operation.value().startsWith(READ)).stream()
            .flatMap(field -> distinct(label, field).stream()
                  .flatMap(state -> stateExample(label, field, state, resolution).stream()));
   }

   /** The states of the field, each example name once, in contract order. */
   private static Collection<ExampleValue> distinct(ExampleLabel label, RequestField field) {
      return field.schema().enumeration().first(MOST_STATES).stream()
            .collect(Collectors.toMap(state -> ExampleName.of(label, field.path(), state.text()), state -> state,
                  (first, repeated) -> first, LinkedHashMap::new))
            .values();
   }

   private Optional<Example> stateExample(ExampleLabel label, RequestField field, ExampleValue state,
         ValueResolution resolution) {
      ExampleKey key = new ExampleKey(operation, ExampleName.of(label, field.path(), state.text()));
      ExampleValues values = new ExampleValues(operation, resolution);
      ResolvedValue designed = new ResolvedValue(state, ValueOrigin.setBy(label));
      return specification.nominalExchange(values)
            .map(exchange -> new ExampleExchange(exchange.request(),
                  exchange.response().withBodyField(field.path(),
                        values.designed(field.path().inResponseBody(), designed))))
            .map(exchange -> new Example(key, label, exchange, values.traces()));
   }

   CoverageGap gap(ExampleLabel label, RequestField field, GapReason reason) {
      return new CoverageGap(operation, field.path().text(), label, reason);
   }

   boolean declaresValidationError() {
      return specification.declaresValidationError();
   }

   List<RequestField> fields() {
      return specification.fields();
   }

   /**
    * The scalar fields a call of this operation answered {@code status} is read on
    * (E2.16).
    */
   ObservedFields observedFields(String status) {
      return specification.observedFields(status);
   }

   /**
    * The parameters its path template names: {@code name} in
    * {@code /pastry/{name}}.
    */
   private Set<String> pathParameters() {
      return PATH_PARAMETER.matcher(operation.value()).results().map(match -> match.group(1))
            .collect(Collectors.toUnmodifiableSet());
   }

   /**
    * The example a scenario produces (E1.3), named {@code name}: the nominal
    * exchange with the scenario's values added at rank 2 of the resolution (PRD
    * §9), each value the request schema rejects noted {@code OutsideContract};
    * none without a success response.
    */
   Optional<Example> scenarioExample(String name, ScenarioTrace scenario, SequencedMap<String, String> cells,
         ValueResolution resolution) {
      ExampleKey key = new ExampleKey(operation, new ExampleName(name));
      ExampleValues values = new ExampleValues(operation,
            resolution.with(new GherkinValues(scenario.reference(), cells)));
      List<ValueNote> rejected = specification.request().rejected(cells);
      return specification.nominalExchange(values)
            .map(exchange -> new Example(key, ExampleLabel.of(scenario), exchange, values.traces().noted(rejected)));
   }
}
