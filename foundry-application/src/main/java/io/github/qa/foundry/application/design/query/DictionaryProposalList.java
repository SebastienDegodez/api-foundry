package io.github.qa.foundry.application.design.query;

import java.util.List;

/**
 * Read model of {@link ListDictionaryProposals} (E4.7): the values proposed to
 * the team space's dictionaries, the most observed first, and the number of
 * exchanges a value must be observed in to be proposed.
 */
public record DictionaryProposalList(List<ProposedValue> proposed, int threshold) {
   public DictionaryProposalList {
      proposed = List.copyOf(proposed);
   }

   /**
    * A value observed in traffic: its field, its value, the number of exchanges it
    * was observed in and the dictionary it is proposed to.
    */
   public record ProposedValue(String field, String value, int observations, String dictionary) {
   }
}
