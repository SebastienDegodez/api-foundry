package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.teamcontext.port.ConfiguredSettings;
import java.nio.file.Path;
import java.util.Optional;
import java.util.stream.Stream;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The settings of the Settings screen read from a {@code config.yaml} text as
 * the runtime reads it (PRD §19, §10): anchors and tags as Jackson gives them
 * (an alias reads as its name), quoted and trailing values read as text, inline
 * blocks read, several documents told apart.
 */
class FileSystemConfiguredSettingsTest {
   private final FileSystemTeamFolder folder = new FileSystemTeamFolder(Path.of("unused"));

   @ParameterizedTest
   @MethodSource("configurations")
   void readsTheSettingsAsTheRuntimeDoes(String text, ConfiguredSettings expected) {
      assertEquals(expected, folder.readConfiguration(text));
   }

   static Stream<Arguments> configurations() {
      return Stream.of(Arguments.of("prLanguage: fr\ntraffic:\n  retentionDays: 30\n", read(true, "fr", "30", 30L)),
            Arguments.of("traffic: {retentionDays: 14}\n", read(true, null, "14", 14L)),
            Arguments.of("traffic:\n  retentionDays: \"9\"\n", read(true, null, "9", null)),
            Arguments.of("traffic:\n  retentionDays: 30 days\n", read(true, null, "30 days", null)),
            Arguments.of("traffic:\n  retentionDays: !!int 30\n", read(true, null, "30", 30L)),
            Arguments.of("base: &l fr\nprLanguage: *l\n", read(true, "l", null, null)),
            Arguments.of("prLanguage: &l fr\n", read(true, "fr", null, null)),
            Arguments.of("traffic:\n  retentionDays:\n", read(true, null, null, null)),
            Arguments.of("traffic:\n  retentionDays: 0\n", read(true, null, "0", null)),
            Arguments.of("prLanguage: fr\n---\nprLanguage: en\n", read(false, "fr", null, null)),
            Arguments.of("", read(true, null, null, null)),
            Arguments.of("prLanguage: [fr\n", ConfiguredSettings.unread()));
   }

   private static ConfiguredSettings read(boolean single, String language, String written, Long days) {
      return new ConfiguredSettings(single, Optional.ofNullable(language), Optional.ofNullable(written),
            Optional.ofNullable(days));
   }
}
