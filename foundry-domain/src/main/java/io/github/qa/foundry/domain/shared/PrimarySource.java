package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.Optional;

/**
 * The source a team space designates primary for the contracts both Microcks
 * and its repository hold (E2.4, PRD §10 {@code sources.primary}): the only one
 * Foundry ever proposes to change; the other, secondary, is compared with it
 * and never changed. Shared kernel of Team context and Contract governance. The
 * repository unless the team designates Microcks.
 */
public enum PrimarySource {
   MICROCKS("microcks"), GIT("git");

   private final String identifier;

   PrimarySource(String identifier) {
      this.identifier = identifier;
   }

   /** {@code microcks} or {@code git}, as {@code config.yaml} writes it. */
   public String identifier() {
      return identifier;
   }

   /**
    * The source that text designates: Microcks for {@code microcks}, whatever its
    * case, the repository otherwise.
    */
   public static PrimarySource designated(String text) {
      return named(text).orElse(GIT);
   }

   /**
    * The source that text names, {@code microcks} or {@code git} whatever its
    * case; none for any other text.
    */
   public static Optional<PrimarySource> named(String text) {
      return Arrays.stream(values()).filter(source -> source.identifier.equalsIgnoreCase(text.strip())).findFirst();
   }
}
