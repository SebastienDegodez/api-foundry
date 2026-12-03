package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * One call observed in traffic, as Test design reads it: its request and its
 * response (E2.3). It becomes a candidate example of the operation it matches;
 * without its response body, a candidate marked incomplete.
 */
public record ObservedCall(ObservedRequest request, ObservedResponse response) {
   static final String INCOMPLETE = "IncompleteExchange";

   /**
    * The candidate example of the call for the operation it matches, named
    * {@code name}, labelled {@code traffic}: its path values and query as
    * parameters, its bodies and status as they were observed, nothing else of the
    * raw traffic (§11 Données); noted {@value #INCOMPLETE} on its response body
    * when the call lacks it.
    */
   Example candidate(OperationMatch match, ExampleName name) {
      ObservedInput input = request.input();
      ExampleRequest example = new ExampleRequest(
            new ExampleParameters(match.values().withParameters(input.queryParameters())),
            input.body().map(ObservedBody::value));
      return new Example(new ExampleKey(match.operation(), name), ExampleLabel.of(Technique.TRAFFIC),
            new ExampleExchange(example, response.example()), new ValueTraces(List.of(), notes()));
   }

   CallTarget target() {
      return request.target();
   }

   private List<ValueNote> notes() {
      return Optional.of(new ValueNote(ValuePath.responseBody(), INCOMPLETE)).filter(note -> response.body().isEmpty())
            .stream().toList();
   }
}
