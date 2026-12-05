package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import java.util.Optional;

/**
 * Reads the texts of the {@code .foundry/} folder of one team space for their
 * edition (E5.3): the text of a dictionary and of the configuration, and how a
 * generation reads a dictionary text. Writes nothing: the folder changes only
 * through the pull request a person opens.
 */
public interface TeamFolderFiles {
   /**
    * The text of this dictionary of the team space; empty when it is not one of
    * its dictionaries.
    */
   Optional<String> dictionaryText(TeamSpaceId teamSpaceId, DictionaryName dictionary);

   /**
    * The text of {@code .foundry/config.yaml}; none when the team space has none
    * of its own to read (absent, not UTF-8 text, or outside its folder).
    */
   Optional<String> configurationText(TeamSpaceId teamSpaceId);

   /**
    * Whether the team space holds a {@code .foundry/config.yaml} that
    * {@link #configurationText} does not read: not UTF-8 text, or a link out of
    * its folder. Such a file is not absent: what it would set is invalid (E4.3,
    * E5.3).
    */
   default boolean configurationUnreadable(TeamSpaceId teamSpaceId) {
      return false;
   }

   /**
    * This dictionary text read as a generation reads it; refused with
    * {@code DictionaryNotReadable} when it cannot be.
    */
   TeamDictionary readDictionary(DictionaryName dictionary, String text);

   /**
    * The text of this file of {@code .foundry/memory/} (E4.2); empty when it is
    * not one of the team space's memory files.
    */
   default Optional<String> memoryText(TeamSpaceId teamSpaceId, DictionaryName file) {
      return Optional.empty();
   }

   /**
    * This configuration text read as Foundry reads {@code config.yaml} at run time
    * (PRD §19, §10): the settings of the Settings screen, so that what the screen
    * shows and what a revision writes are what the reception and the pull requests
    * apply. A folder that cannot read it gives
    * {@link ConfiguredSettings#unread()}.
    */
   default ConfiguredSettings readConfiguration(String text) {
      return ConfiguredSettings.unread();
   }
}
