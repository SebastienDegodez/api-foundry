package io.github.qa.foundry.domain.contract;

/** The operations and the facts of a contract outline (E1.9, E1.18). */
public record OutlineBody(OperationOutlines operations, OutlineFacts facts) {
   /** A body without mark: no contract-wide security rule reads it. */
   public OutlineBody(OperationOutlines operations, ContractTerms terms) {
      this(operations, new OutlineFacts(terms, ContractMarks.none()));
   }
}
