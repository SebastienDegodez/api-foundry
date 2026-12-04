package io.github.qa.foundry.domain.contract;

/**
 * A response added at the end of an operation's responses (E1.9, E1.15): the
 * operation, where it is declared, and the response it gains.
 */
public record ResponseAddition(Location operation, AddedResponse response) implements ContractEdit {
   /** The line of the contract where the edit applies, from 1. */
   public Line line() {
      return operation.line();
   }
}
