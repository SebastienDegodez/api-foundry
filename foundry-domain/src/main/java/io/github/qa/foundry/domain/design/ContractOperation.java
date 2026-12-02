package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * One operation of a REST contract: its key and what it exchanges, its request
 * and every response it declares.
 */
public record ContractOperation(OperationKey operation, OperationSpec spec) {
   /**
    * The {@code nominal} example of the operation: its request's values and its
    * first declared success response, each value resolved in the order of PRD §9
    * and traced to its origin; none without a success response.
    */
   public Optional<Example> nominalExample(ValueResolution resolution) {
      ExampleKey key = new ExampleKey(operation, Technique.NOMINAL);
      ExampleValues values = new ExampleValues(operation, resolution);
      return spec.nominalExchange(values).map(exchange -> new Example(key, exchange, values.traces()));
   }

   /**
    * The example a scenario produces (E1.3): the nominal exchange with the
    * scenario's values added at rank 2 of the resolution (PRD §9), each value the
    * request schema rejects noted {@code OutsideContract}; none without a success
    * response.
    */
   Optional<Example> scenarioExample(String name, ScenarioTrace scenario, SequencedMap<String, String> cells,
         ValueResolution resolution) {
      ExampleKey key = new ExampleKey(operation, Technique.GHERKIN, name);
      ExampleValues values = new ExampleValues(operation,
            resolution.with(new GherkinValues(scenario.reference(), cells)));
      List<ValueNote> rejected = spec.request().rejected(cells);
      return spec.nominalExchange(values)
            .map(exchange -> new Example(key, exchange, values.traces().noted(rejected), Optional.of(scenario)));
   }
}
