package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The pull request language and the retention of {@code .foundry/config.yaml}
 * (PRD §19 Settings, §10), revised without touching any other line (E5.3); a
 * line it would not revise as written is refused.
 */
class SpaceSettingsTextTest {
   private static final RetentionDays FOURTEEN = RetentionDays.written("14");
   private static final PrLanguage ENGLISH = new PrLanguage("en");

   @ParameterizedTest
   @MethodSource("revisedRetentions")
   void revisesOnlyTheRetentionLine(String configuration, String revised) {
      assertEquals(revised, new ConfigurationText(configuration).withRetention(FOURTEEN).value());
   }

   static Stream<Arguments> revisedRetentions() {
      return Stream.of(
            Arguments.of("seed: 1\ntraffic:\n  retentionDays: 30\nai: none\n",
                  "seed: 1\ntraffic:\n  retentionDays: 14\nai: none\n"),
            Arguments.of("traffic:\r\n  retentionDays: \"30\" # team\r\n",
                  "traffic:\r\n  retentionDays: 14 # team\r\n"),
            Arguments.of("traffic:\n    enabled: true\nai: none\n",
                  "traffic:\n    retentionDays: 14\n    enabled: true\nai: none\n"),
            Arguments.of("traffic:\nai: none\n", "traffic:\n  retentionDays: 14\nai: none\n"),
            Arguments.of("seed: 1\n", "seed: 1\ntraffic:\n  retentionDays: 14\n"),
            Arguments.of("seed: 1", "seed: 1\ntraffic:\n  retentionDays: 14\n"),
            Arguments.of("seed: 1\r\n", "seed: 1\r\ntraffic:\r\n  retentionDays: 14\r\n"),
            Arguments.of("", "traffic:\n  retentionDays: 14\n"),
            Arguments.of("seed: 1\ntraffic:", "seed: 1\ntraffic:\n  retentionDays: 14\n"));
   }

   @ParameterizedTest
   @MethodSource("revisedLanguages")
   void revisesOnlyTheLanguageLine(String configuration, String revised) {
      assertEquals(revised, new ConfigurationText(configuration).withLanguage(ENGLISH).value());
   }

   static Stream<Arguments> revisedLanguages() {
      return Stream.of(Arguments.of("seed: 1\nprLanguage: fr\nai: none\n", "seed: 1\nprLanguage: en\nai: none\n"),
            Arguments.of("seed: 1\n", "seed: 1\nprLanguage: en\n"),
            Arguments.of("seed: 1", "seed: 1\nprLanguage: en\n"),
            Arguments.of("seed: 1\r\n", "seed: 1\r\nprLanguage: en\r\n"), Arguments.of("", "prLanguage: en\n"));
   }

   @Test
   void aTrafficBlockWrittenInlineIsNotEditable() {
      ConfigurationText inline = new ConfigurationText("traffic: {retentionDays: 30}\n");

      SettingNotEditable refused = assertThrows(SettingNotEditable.class, () -> inline.withRetention(FOURTEEN));

      assertEquals("traffic.retentionDays", refused.setting());
   }

   @ParameterizedTest
   @ValueSource(strings = {"traffic:\n  retentionDays: 30 days\n", "traffic:\n  retentionDays: !!int 30\n",
         "traffic:\n  retentionDays: &days 30\n", "traffic:\n  retentionDays: '30' extra\n"})
   void aRetentionLineHoldingMoreThanItsValueAndACommentIsNotEditable(String configuration) {
      ConfigurationText text = new ConfigurationText(configuration);

      SettingNotEditable refused = assertThrows(SettingNotEditable.class, () -> text.withRetention(FOURTEEN));

      assertEquals("traffic.retentionDays", refused.setting());
   }

   @ParameterizedTest
   @ValueSource(strings = {"prLanguage: &l fr\n", "prLanguage: !!str fr\n", "prLanguage: fr fr\n"})
   void aLanguageLineHoldingMoreThanItsValueAndACommentIsNotEditable(String configuration) {
      ConfigurationText text = new ConfigurationText(configuration);

      SettingNotEditable refused = assertThrows(SettingNotEditable.class, () -> text.withLanguage(ENGLISH));

      assertEquals("prLanguage", refused.setting());
   }
}
