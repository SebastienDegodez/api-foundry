package io.github.qa.foundry.application.proposal.api;

import java.util.List;

/**
 * Published record: what the producer reports about the proposal as a whole, a
 * reason ({@code UnusedDictionary}) and its parameters.
 */
public record ProposalNoteDraft(String reason, List<String> parameters) {
   public ProposalNoteDraft {
      parameters = List.copyOf(parameters);
   }
}
