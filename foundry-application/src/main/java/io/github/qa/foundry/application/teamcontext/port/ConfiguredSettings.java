package io.github.qa.foundry.application.teamcontext.port;

import java.util.Optional;

/**
 * The settings of the Settings screen as Foundry reads {@code config.yaml} at
 * run time (PRD §19, §10, §11 Languages and Données): whether the text is one
 * YAML document, its {@code prLanguage} as a scalar, and its
 * {@code traffic.retentionDays} as written (a scalar, quoted or not) and as the
 * whole number of days the reception applies, only when it is one.
 */
public record ConfiguredSettings(boolean singleDocument, Optional<String> language, Optional<String> retentionWritten,
      Optional<Long> retentionDays) {

   /** What a team folder that cannot read a configuration gives: nothing. */
   public static ConfiguredSettings unread() {
      return new ConfiguredSettings(false, Optional.empty(), Optional.empty(), Optional.empty());
   }
}
