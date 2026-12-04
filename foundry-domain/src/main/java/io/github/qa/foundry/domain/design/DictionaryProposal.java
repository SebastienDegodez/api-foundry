package io.github.qa.foundry.domain.design;

/**
 * A value observed in traffic proposed to a dictionary of the team (E4.7): the
 * value with its count, and the dictionary's file name.
 */
public record DictionaryProposal(ObservedValueCount count, String dictionary) {
   public TrafficValue value() {
      return count.value();
   }

   public int observations() {
      return count.observations();
   }
}
