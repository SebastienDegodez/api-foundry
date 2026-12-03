package io.github.qa.foundry.domain.contract;

import java.util.Locale;

/**
 * Where an audited contract was read (E1.1, E1.9): Microcks, the team's git
 * repository, or a file the CLI was given.
 */
public enum SourceKind {
   MICROCKS, GIT, FILE;

   /** The source as written: {@code microcks}, {@code git}, {@code file}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT);
   }

   /** The source written {@code microcks}, {@code git} or {@code file}. */
   public static SourceKind named(String identifier) {
      return valueOf(identifier.toUpperCase(Locale.ROOT));
   }
}
