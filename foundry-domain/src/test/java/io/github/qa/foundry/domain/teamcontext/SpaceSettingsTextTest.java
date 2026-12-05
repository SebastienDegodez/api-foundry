package io.github.qa.foundry.domain.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The pull request language and the retention of {@code .foundry/config.yaml}
 * (PRD §19 Settings, §10), read as written and revised without touching any
 * other line (E5.3).
 */
class SpaceSettingsTextTest {
   private static final RetentionDays FOURTEEN = RetentionDays.written("14");
   private static final PrLanguage ENGLISH = new PrLanguage("en");

   @ParameterizedTest
   @MethodSource("retentions")
   void readsTheRetentionOfTheTrafficBlock(String configuration, Optional<String> retention) {
      assertEquals(retention, new ConfigurationText(configuration).retention());
   }

   static Stream<Arguments> retentions() {
      return Stream.of(Arguments.of("traffic:\n  retentionDays: 30\n", Optional.of("30")),
            Arguments.of("seed: 1\ntraffic: # kept\n  enabled: true\n  retentionDays: \"9\" # team\nai: none\n",
                  Optional.of("9")),
            Arguments.of("traffic:\r\n    retentionDays: '12'\r\n", Optional.of("12")),
            Arguments.of("traffic:\n  bodyAliases:\n    retentionDays: 3\n  enabled: true\n", Optional.empty()),
            Arguments.of("retentionDays: 5\ntraffic:\n  enabled: true\n", Optional.empty()),
            Arguments.of("traffic:\n  enabled: true\nother:\n  retentionDays: 4\n", Optional.empty()),
            Arguments.of("seed: 1\n", Optional.empty()), Arguments.of("", Optional.empty()));
   }

   @ParameterizedTest
   @MethodSource("languages")
   void readsTheTopLevelLanguage(String configuration, Optional<String> language) {
      assertEquals(language, new ConfigurationText(configuration).language());
   }

   static Stream<Arguments> languages() {
      return Stream.of(Arguments.of("seed: 1\nprLanguage: fr\n", Optional.of("fr")),
            Arguments.of("prLanguage: 'en' # team\n", Optional.of("en")),
            Arguments.of("pr:\n  prLanguage: fr\n", Optional.empty()), Arguments.of("", Optional.empty()));
   }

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
}
