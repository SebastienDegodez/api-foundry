package io.github.qa.foundry.infrastructure.microcks;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * An importer name read from Microcks never forges a log line: every control
 * character, and every Unicode line or paragraph separator, becomes a
 * {@code ?}.
 */
class LoggedTextTest {
   @Test
   void replacesEveryControlCharacterOfAName() {
      List<String> names = List.of("Shop API importer", "evil\r\nWARNING forged line", "tab\there",
            "escape" + (char) 0x1b + "[31m", "next" + (char) 0x85 + "line",
            "sep" + (char) 0x2028 + "and" + (char) 0x2029, "delete" + (char) 0x7f, "Équipe Paiements");

      assertEquals(List.of("Shop API importer", "evil??WARNING forged line", "tab?here", "escape?[31m", "next?line",
            "sep?and?", "delete?", "Équipe Paiements"), names.stream().map(LoggedText::printable).toList());
   }
}
