package io.github.qa.foundry.domain.design;

import java.util.List;

/** An operation of a consolidated document and what its calls gave. */
public record ConsolidatedOperation(OperationCalls calls, OperationInference inference) {
   public TrafficOperation operation() {
      return calls.operation();
   }

   public int count() {
      return calls.calls().size();
   }

   public List<InferredField> fields() {
      return inference.fields();
   }
}
