package io.github.qa.foundry.domain.design;

import java.util.Locale;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The query parameters a consolidated document never names, as Traffic
 * observation reads a credential (§11 Données): these names, without case.
 */
public record HiddenParameters(Set<String> names) {
   public HiddenParameters {
      names = names.stream().map(name -> name.toLowerCase(Locale.ROOT)).collect(Collectors.toUnmodifiableSet());
   }

   boolean hides(String name) {
      return names.contains(name.strip().toLowerCase(Locale.ROOT));
   }
}
