package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;

/**
 * Who is right on a divergence, as a person of the team that owns its API
 * decides it (E2.10, principle 1): the contract is outdated, the implementation
 * looks wrong, or the divergence's rule is ignored for its API (E2.6).
 */
public enum DivergenceChoice {
   CONTRACT_OUTDATED, IMPLEMENTATION_SUSPECT, RULE_IGNORED;

   /** The choice as written: {@code contract-outdated}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** The choice written so, none for any other text. */
   public static Optional<DivergenceChoice> named(String identifier) {
      return Arrays.stream(values()).filter(choice -> choice.identifier().equals(identifier)).findFirst();
   }
}
