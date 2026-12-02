package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * What the producer reports about a proposal as a whole: a reason
 * ({@code UnusedDictionary}) and its parameters ({@code vat-numbers.yaml},
 * {@code vatNumber}); the entry point picks the text.
 */
public record ProposalNote(String reason, List<String> parameters) {
   public ProposalNote {
      parameters = List.copyOf(parameters);
   }
}
