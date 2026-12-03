package io.github.qa.foundry.domain.traffic;

import java.util.List;
import java.util.SortedSet;
import java.util.TreeSet;

/**
 * The credentials a recording carries unmasked (§11 Données, E2.17): the names
 * of its credential headers and of its credential query parameters, each
 * sorted; any of them refuses the recording, naming them.
 */
public final class ExposedCredentials {
   private final SortedSet<String> headers;
   private final SortedSet<String> queryParameters;

   public ExposedCredentials(SortedSet<String> headers, SortedSet<String> queryParameters) {
      this.headers = new TreeSet<>(headers);
      this.queryParameters = new TreeSet<>(queryParameters);
   }

   public boolean any() {
      return !headers.isEmpty() || !queryParameters.isEmpty();
   }

   public List<String> headers() {
      return List.copyOf(headers);
   }

   public List<String> queryParameters() {
      return List.copyOf(queryParameters);
   }
}
