package io.github.qa.foundry.domain.design;

import java.util.HashSet;
import java.util.Locale;
import java.util.Set;
import java.util.stream.IntStream;

/**
 * The ids already taken by the workflows of one request, and the next one free
 * for a name: in ASCII, lower case, at most {@value #LONGEST_ID} characters,
 * {@code -2}, {@code -3}… when taken (E3.3).
 */
final class WorkflowIds {
   static final int LONGEST_ID = 64;
   private static final String UNNAMED = "lifecycle";

   private final Set<String> taken;

   WorkflowIds(Set<String> taken) {
      this.taken = new HashSet<>(taken);
   }

   WorkflowId next(String name) {
      String ascii = name.toLowerCase(Locale.ROOT).replaceAll("[^a-z0-9_]+", "-").replaceAll("^-+|-+$", "");
      String trimmed = ascii.substring(0, Math.min(LONGEST_ID, ascii.length())).replaceAll("-+$", "");
      String base = trimmed.isEmpty() ? UNNAMED : trimmed;
      String id = IntStream.iterate(1, rank -> rank + 1).mapToObj(rank -> rank == 1 ? base : base + "-" + rank)
            .filter(candidate -> !taken.contains(candidate)).findFirst().orElseThrow();
      taken.add(id);
      return new WorkflowId(id);
   }
}
