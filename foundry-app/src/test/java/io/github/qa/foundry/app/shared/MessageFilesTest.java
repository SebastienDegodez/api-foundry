package io.github.qa.foundry.app.shared;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.text.MessageFormat;
import java.util.Properties;
import java.util.Map;
import java.util.TreeSet;
import java.util.regex.Pattern;
import java.util.stream.Stream;
import io.github.qa.foundry.domain.shared.Language;
import org.junit.jupiter.api.Test;

/**
 * One message file per language (§11 Langues): every key of the English file
 * exists in the French file and the other way round, each with a text and the
 * same parameters.
 */
class MessageFilesTest {
   private static final Properties ENGLISH = load("i18n/messages.properties");
   private static final Properties FRENCH = load("i18n/messages_fr.properties");

   @Test
   void everyKeyExistsInBothLanguages() {
      assertFalse(ENGLISH.isEmpty(), "the English message file holds messages");
      assertEquals(new TreeSet<>(ENGLISH.stringPropertyNames()), new TreeSet<>(FRENCH.stringPropertyNames()));
   }

   @Test
   void everyMessageHasATextAndTheSameParametersInBothLanguages() {
      ENGLISH.stringPropertyNames().forEach(key -> {
         String english = ENGLISH.getProperty(key);
         String french = FRENCH.getProperty(key, "");
         assertTrue(!english.isBlank() && !french.isBlank(), key + " has a text in both languages");
         assertEquals(parameterCount(english), parameterCount(french), key + " takes the same parameters");
      });
   }

   @Test
   void everyApostropheIsWrittenTwiceAsMessagePatternsRequire() {
      Pattern lone = Pattern.compile("(?<!')'(?!')");
      Stream.of(ENGLISH, FRENCH)
            .forEach(messages -> messages.stringPropertyNames()
                  .forEach(key -> assertFalse(lone.matcher(messages.getProperty(key)).find(),
                        key + " writes its apostrophes '' (MessageFormat)")));
   }

   @Test
   void thePageReadsItsLabelsWithOneApostropheAndItsParametersToFill() {
      Map<String, String> french = Messages.ui(Language.FRENCH);

      assertEquals("Espace d'équipe : {0}", french.get("ui.teamSpace"));
      assertEquals("Partitions d'équivalence", french.get("ui.technique.equivalence-partitions"));
      assertEquals("Espace d'équipe : {0} · graine {1} · exemples {2}", french.get("ui.teamSpace.settings"));
      assertEquals("Team space: {0}", Messages.ui(Language.ENGLISH).get("ui.teamSpace"));
   }

   private static int parameterCount(String message) {
      return new MessageFormat(message).getFormatsByArgumentIndex().length;
   }

   private static Properties load(String resource) {
      Properties messages = new Properties();
      try (InputStream in = MessageFilesTest.class.getClassLoader().getResourceAsStream(resource)) {
         messages.load(new InputStreamReader(in, StandardCharsets.UTF_8));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
      return messages;
   }
}
