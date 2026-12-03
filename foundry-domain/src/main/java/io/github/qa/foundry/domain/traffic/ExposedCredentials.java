package io.github.qa.foundry.domain.traffic;

import java.util.List;
import java.util.SortedSet;
import java.util.TreeSet;

/**
 * The names of the credential headers a recording carries unmasked, sorted (§11
 * Données, E2.17): any of them refuses the recording, naming them.
 */
public final class ExposedCredentials {
   private final SortedSet<String> names;

   public ExposedCredentials(SortedSet<String> names) {
      this.names = new TreeSet<>(names);
   }

   public boolean any() {
      return !names.isEmpty();
   }

   public List<String> names() {
      return List.copyOf(names);
   }
}
