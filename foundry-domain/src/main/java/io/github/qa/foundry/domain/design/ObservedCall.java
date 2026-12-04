package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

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
   Example candidate(OperationMatch match, ExampleName name, ValueTraces outside) {
      ObservedInput input = request.input();
      ExampleRequest example = new ExampleRequest(new ExampleParameters(parameters(match)),
            input.body().map(ObservedBody::value));
      return new Example(new ExampleKey(match.operation(), name), ExampleLabel.of(Technique.TRAFFIC),
            new ExampleExchange(example, response.example()), outside.noted(notes()));
   }

   CallTarget target() {
      return request.target();
   }

   String status() {
      return response.status();
   }

   ResponseShape responseShape() {
      return response.shape();
   }

   /**
    * What the call carries that a field of its operation is read from (E2.16): its
    * path and query values, its bodies.
    */
   ObservedValues values(OperationMatch match) {
      return new ObservedValues(new ObservedParameters(parameters(match)),
            new ObservedBodies(document(request.input().body()), document(response.body())));
   }

   private SequencedMap<String, ExampleValue> parameters(OperationMatch match) {
      return match.values().withParameters(request.input().queryParameters());
   }

   private static ObservedDocument document(Optional<ObservedBody> body) {
      return body.map(observed -> ObservedDocument.of(observed.value().json())).orElse(ObservedDocument.EMPTY);
   }

   private List<ValueNote> notes() {
      return Optional.of(new ValueNote(ValuePath.responseBody(), INCOMPLETE)).filter(note -> response.body().isEmpty())
            .stream().toList();
   }
}
