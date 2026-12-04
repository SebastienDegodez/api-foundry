package io.github.qa.foundry.application.teamcontext.query;

import java.util.List;

/**
 * Read model of the memory zone of the Context screen (E4.2): the values
 * proposed for promotion, the most confirmed first, with their confirmations;
 * the files of {@code .foundry/memory/} with their field and their number of
 * values; the confirmations a value needs to be proposed.
 */
public record TeamMemoryOverview(List<ProposedValue> proposed, List<PromotedFile> promoted, int threshold) {
   public TeamMemoryOverview {
      proposed = List.copyOf(proposed);
      promoted = List.copyOf(promoted);
   }

   /** A learned value proposed for promotion. */
   public record ProposedValue(String field, String value, int confirmations) {
   }

   /** A file of {@code .foundry/memory/}. */
   public record PromotedFile(String file, String field, int values) {
   }
}
