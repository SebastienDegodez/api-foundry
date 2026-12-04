package io.github.qa.foundry.domain.design;

/**
 * An operation the calls of a bound flow used and the contract does not
 * document, with its calls and the statuses they got (E2.18).
 */
public record UndocumentedOperation(DecidedOperation operation, ObservedStatuses statuses) {
   /** How many calls used it. */
   public int calls() {
      return statuses.calls();
   }

   UndocumentedOperation plus(UndocumentedOperation other) {
      return new UndocumentedOperation(operation, statuses.plus(other.statuses));
   }
}
