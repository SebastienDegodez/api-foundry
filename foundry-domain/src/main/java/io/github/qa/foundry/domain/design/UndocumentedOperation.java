package io.github.qa.foundry.domain.design;

/**
 * An operation the calls of a bound flow used and the contract does not
 * document, and its calls (E2.18).
 */
public record UndocumentedOperation(DecidedOperation operation, int calls) {
   UndocumentedOperation plus(UndocumentedOperation other) {
      return new UndocumentedOperation(operation, calls + other.calls);
   }
}
