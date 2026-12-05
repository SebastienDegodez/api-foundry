package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.teamcontext.api.ReviseTeamFolder;
import io.github.qa.foundry.application.teamcontext.port.ConfiguredSettings;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettings;
import io.github.qa.foundry.application.teamcontext.query.RetrieveSpaceSettingsHandler;
import io.github.qa.foundry.application.teamcontext.query.SpaceSettings;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfigurationNotEditable;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The settings of the Settings screen (PRD §19, §10) read and revised as the
 * runtime reads {@code config.yaml}: the reading of each text is given here as
 * the YAML reader of the runtime would answer (proven by the infrastructure
 * tests), so that these tests pin what the use cases do with it.
 */
class SpaceSettingsHandlersTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("payments-team");
   private final ReadConfigurations folder = new ReadConfigurations();

   @Test
   void aRevisionThatWouldNotReadAsOneDocumentIsRefused() {
      folder.configuration("prLanguage: fr\n---\nseed: 1\n", read(false, "fr", null, null));
      folder.reading("prLanguage: en\n---\nseed: 1\n", read(false, "en", null, null));

      assertThrows(ConfigurationNotEditable.class,
            () -> new ReviseTeamFolder(folder).spaceSettings(TEAM, Optional.of("en"), Optional.empty()));
   }

   @Test
   void aRevisionWhoseRetentionWouldReadOtherwiseIsRefused() {
      folder.configuration("traffic:\n  retentionDays: 30\n", read(true, null, "30", 30L));
      folder.reading("traffic:\n  retentionDays: 14\n", read(true, null, "fourteen", null));

      assertThrows(ConfigurationNotEditable.class,
            () -> new ReviseTeamFolder(folder).spaceSettings(TEAM, Optional.empty(), Optional.of("14")));
   }

   @Test
   void aRevisionThatChangesTheSettingLeftOutIsRefused() {
      folder.configuration("prLanguage: fr\ntraffic:\n  retentionDays: 30\n", read(true, "fr", "30", 30L));
      folder.reading("prLanguage: fr\ntraffic:\n  retentionDays: 14\n", read(true, "en", "14", 14L));

      assertThrows(ConfigurationNotEditable.class,
            () -> new ReviseTeamFolder(folder).spaceSettings(TEAM, Optional.empty(), Optional.of("14")));
   }

   @Test
   void aRevisionThatReadsAsIntendedIsGiven() {
      folder.configuration("prLanguage: fr\ntraffic:\n  retentionDays: \"9\"\n", read(true, "fr", "9", null));
      folder.reading("prLanguage: en\ntraffic:\n  retentionDays: \"9\"\n", read(true, "en", "9", null));

      assertEquals("prLanguage: en\ntraffic:\n  retentionDays: \"9\"\n",
            new ReviseTeamFolder(folder).spaceSettings(TEAM, Optional.of("en"), Optional.empty()).revised());
   }

   @Test
   void theSettingsShownAreTheOnesTheRuntimeReads() {
      folder.configuration("traffic: {retentionDays: 14}\n", read(true, "fr", "14", 14L));

      SpaceSettings settings = new RetrieveSpaceSettingsHandler(folder).handle(new RetrieveSpaceSettings(TEAM));

      assertEquals(new SpaceSettings("fr", true, "14", true, 1, 30), settings);
   }

   @Test
   void aQuotedRetentionIsShownAsWrittenAndMarkedNotValid() {
      folder.configuration("prLanguage: l\ntraffic:\n  retentionDays: \"9\"\n", read(true, "l", "9", null));

      SpaceSettings settings = new RetrieveSpaceSettingsHandler(folder).handle(new RetrieveSpaceSettings(TEAM));

      assertEquals(new SpaceSettings("l", false, "9", false, 1, 30), settings);
   }

   @Test
   void withoutAConfigurationTheDefaultsAreShown() {
      SpaceSettings settings = new RetrieveSpaceSettingsHandler(folder).handle(new RetrieveSpaceSettings(TEAM));

      assertEquals(new SpaceSettings("en", true, "7", true, 1, 30), settings);
   }

   @Test
   void aRetentionIsValidOnlyFromOneToThirtyDays() {
      folder.configuration("traffic:\n  retentionDays: 31\n", read(true, null, "31", 31L));
      assertFalse(new RetrieveSpaceSettingsHandler(folder).handle(new RetrieveSpaceSettings(TEAM)).retentionValid());
      folder.configuration("traffic:\n  retentionDays: 30\n", read(true, null, "30", 30L));
      assertTrue(new RetrieveSpaceSettingsHandler(folder).handle(new RetrieveSpaceSettings(TEAM)).retentionValid());
      folder.configuration("traffic:\n  retentionDays: 1\n", read(true, null, "1", 1L));
      assertTrue(new RetrieveSpaceSettingsHandler(folder).handle(new RetrieveSpaceSettings(TEAM)).retentionValid());
   }

   private static ConfiguredSettings read(boolean single, String language, String written, Long days) {
      return new ConfiguredSettings(single, Optional.ofNullable(language), Optional.ofNullable(written),
            Optional.ofNullable(days));
   }

   /** One team's configuration, and how the runtime reads each text. */
   private static final class ReadConfigurations implements TeamFolderFiles {
      private final Map<String, ConfiguredSettings> readings = new HashMap<>();
      private String configuration;

      void configuration(String text, ConfiguredSettings reading) {
         configuration = text;
         readings.put(text, reading);
      }

      void reading(String text, ConfiguredSettings reading) {
         readings.put(text, reading);
      }

      @Override
      public Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary) {
         return Optional.empty();
      }

      @Override
      public Optional<String> configurationText(TeamSpaceId teamSpaceId) {
         return Optional.ofNullable(configuration);
      }

      @Override
      public TeamDictionary readDictionary(DictionaryName dictionary, String text) {
         throw new DictionaryNotReadable(dictionary);
      }

      @Override
      public ConfiguredSettings readConfiguration(String text) {
         return readings.getOrDefault(text, ConfiguredSettings.unread());
      }
   }
}
