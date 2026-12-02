package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.io.IOException;
import java.io.InputStream;
import io.github.qa.foundry.domain.proposal.CheckOutcome;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Properties;
import java.util.Set;
import java.util.TreeSet;
import org.junit.jupiter.api.Test;

/**
 * The French and English message files of the CLI hold the same keys (E1.21).
 */
class MessageFilesTest {
   @Test
   void bothLanguagesHoldTheSameKeys() throws IOException {
      assertEquals(keys("/i18n/cli-messages.properties"), keys("/i18n/cli-messages_fr.properties"));
   }

   /**
    * Every check, finding reason and outcome the core publishes has its message in
    * both languages: a missing one would stop the report half-way.
    */
   @Test
   void everyCheckFindingAndOutcomeHasItsMessage() throws IOException {
      Set<String> needed = new TreeSet<>();
      Arrays.stream(DeliveryCheck.values()).map(check -> "check." + check.code()).forEach(needed::add);
      Arrays.stream(FindingReason.values()).map(reason -> "finding." + reason.code()).forEach(needed::add);
      Arrays.stream(CheckOutcome.values()).map(outcome -> "outcome." + outcome.name().toLowerCase(Locale.ROOT))
            .forEach(needed::add);

      for (String bundle : List.of("/i18n/cli-messages.properties", "/i18n/cli-messages_fr.properties")) {
         Set<String> missing = new TreeSet<>(needed);
         missing.removeAll(keys(bundle));
         assertEquals(Set.of(), missing, bundle);
      }
   }

   private static Set<String> keys(String resource) throws IOException {
      Properties messages = new Properties();
      try (InputStream file = MessageFilesTest.class.getResourceAsStream(resource)) {
         messages.load(file);
      }
      return new TreeSet<>(messages.stringPropertyNames());
   }
}
