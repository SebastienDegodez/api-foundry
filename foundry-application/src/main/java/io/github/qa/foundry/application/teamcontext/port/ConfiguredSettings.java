package io.github.qa.foundry.application.teamcontext.port;

import java.util.Optional;

/**
 * The settings of the Settings screen as Foundry reads {@code config.yaml} at
 * run time (PRD §19, §10, §11 Languages and Données): whether the text is one
 * YAML document, its {@code prLanguage} as a scalar, and its
 * {@code traffic.retentionDays} as written (a scalar, quoted or not) and as a
 * whole number of days, only when it is one, before any bound: the reception
 * keeps only 1 to 30 days, and reads any other value as 7.
 */
public record ConfiguredSettings(boolean singleDocument, Optional<String> language, Optional<String> retentionWritten,
      Optional<Long> retentionDays) {

   /** What a team folder that cannot read a configuration gives: nothing. */
   public static ConfiguredSettings unread() {
      return new ConfiguredSettings(false, Optional.empty(), Optional.empty(), Optional.empty());
   }
}
