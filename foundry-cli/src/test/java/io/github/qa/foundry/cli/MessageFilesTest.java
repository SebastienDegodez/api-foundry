package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.io.IOException;
import java.io.InputStream;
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
      assertEquals(keys("/i18n/messages.properties"), keys("/i18n/messages_fr.properties"));
   }

   private static Set<String> keys(String resource) throws IOException {
      Properties messages = new Properties();
      try (InputStream file = MessageFilesTest.class.getResourceAsStream(resource)) {
         messages.load(file);
      }
      return new TreeSet<>(messages.stringPropertyNames());
   }
}
