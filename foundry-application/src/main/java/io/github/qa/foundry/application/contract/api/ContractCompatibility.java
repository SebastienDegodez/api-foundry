package io.github.qa.foundry.application.contract.api;

import java.util.List;

/**
 * Published language: the compatibility of a proposed contract with the one it
 * replaces (E1.14), by the algorithm it cites ({@code diff.classifier v1},
 * E1.12): {@code unchanged}, {@code compatible}, {@code risky} or
 * {@code breaking}, or {@code unavailable} when a text could not be read or was
 * too large to compare; the current version and the one suggested, empty when
 * the current one is not numbered; each change, the most severe first.
 */
public record ContractCompatibility(String algorithm, String compatibility, String currentVersion,
      String suggestedVersion, List<CompatibilityChangeView> changes) {
   public ContractCompatibility {
      changes = List.copyOf(changes);
   }
}
