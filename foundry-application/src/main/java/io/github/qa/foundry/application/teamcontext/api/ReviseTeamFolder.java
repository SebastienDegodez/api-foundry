package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotReadable;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import io.github.qa.foundry.domain.teamcontext.MemoryFileNotReadable;
import io.github.qa.foundry.domain.teamcontext.MemoryFiles;
import io.github.qa.foundry.domain.teamcontext.MemoryText;
import io.github.qa.foundry.domain.teamcontext.MemoryValue;
import java.util.List;
import java.util.Optional;
import java.util.function.Function;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThreshold;
import io.github.qa.foundry.domain.teamcontext.ConfigurationNotFound;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotFound;
import io.github.qa.foundry.domain.teamcontext.DictionaryText;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.ConfigurationNotEditable;
import io.github.qa.foundry.application.teamcontext.port.ConfiguredSettings;
import io.github.qa.foundry.domain.teamcontext.RetentionDays;

/**
 * Published query: a file of a team space's folder revised by an edit, a
 * dictionary, the confidence threshold (E5.3) or a memory file a learned value
 * is promoted to (E4.2). An edit a generation could not read is refused: a
 * blank line of a dictionary ({@code DictionaryLineEmpty}), a dictionary of
 * another shape ({@code DictionaryNotReadable}), a threshold out of its range
 * ({@code ConfidenceThresholdInvalid}); a dictionary the team space does not
 * have is {@code DictionaryNotFound} (§11 Isolation); a value observed in
 * traffic is added to a dictionary as its last line (E4.7), a threshold edit
 * without a configuration of its own is {@code ConfigurationNotFound}; the
 * settings of the Settings screen revise the configuration line by line. An
 * edited dictionary is written with the line endings of its file. It writes
 * nothing.
 */
public final class ReviseTeamFolder {
   private static final String DICTIONARIES = ".foundry/dictionaries/";
   private static final String CONFIGURATION = ".foundry/config.yaml";

   private static final String MEMORY = ".foundry/memory/";

   private final TeamFolderFiles files;
   private final TeamMemorySource memory;

   public ReviseTeamFolder(TeamFolderFiles files) {
      this(files, new TeamMemorySource(teamSpaceId -> List.of(), MemoryJournal.none()));
   }

   /** The same revisions, and that of a memory file (E4.2). */
   public ReviseTeamFolder(TeamFolderFiles files, TeamFolder folder, MemoryJournal journal) {
      this(files, new TeamMemorySource(folder::readMemory, journal));
   }

   private ReviseTeamFolder(TeamFolderFiles files, TeamMemorySource memory) {
      this.files = files;
      this.memory = memory;
   }

   /** The dictionary of the team space with this edited text. */
   public TeamFolderRevision dictionary(TeamSpaceId teamSpaceId, String dictionary, String text) {
      if (dictionary.isBlank()) {
         throw new DictionaryNotFound(dictionary);
      }
      DictionaryName name = new DictionaryName(dictionary);
      String current = files.dictionaryText(teamSpaceId, name).orElseThrow(() -> new DictionaryNotFound(name.value()));
      DictionaryText revised = new DictionaryText(text).checkedFor(name).writtenLike(current);
      files.readDictionary(name, revised.value());
      return new TeamFolderRevision(DICTIONARIES + name.value(), current, revised.value());
   }

   /**
    * The configuration of the team space with this confidence threshold, only the
    * threshold's line changed.
    */
   public TeamFolderRevision confidenceThreshold(TeamSpaceId teamSpaceId, String threshold) {
      ConfigurationText current = new ConfigurationText(
            files.configurationText(teamSpaceId).orElseThrow(ConfigurationNotFound::new));
      ConfigurationText revised = current.withThreshold(ConfidenceThreshold.written(threshold));
      return new TeamFolderRevision(CONFIGURATION, current.value(), revised.value());
   }

   /**
    * The memory file of the team space with this learned value added (E4.2): the
    * first file of {@code .foundry/memory/} whose field is the value's, or
    * {@code .foundry/memory/<field>.yaml} created; refused with
    * {@code LearnedValueNotFound} unless the team space's memory proposes the
    * value, and with {@code MemoryFileNotReadable} when the revised file would not
    * read as a generation reads it.
    */
   public TeamFolderRevision memory(TeamSpaceId teamSpaceId, String field, String value) {
      MemoryFiles promoted = new MemoryFiles(memory.promoted().apply(teamSpaceId));
      LearnedValue proposed = LearnedValue.named(field, value)
            .filter(learned -> memory.journal().memory(teamSpaceId).proposal(learned, promoted).isPresent())
            .orElseThrow(() -> new LearnedValueNotFound(field, value));
      DictionaryName name = promoted.fileFor(proposed.field()).orElseGet(() -> promoted.newFileFor(proposed.field()));
      String current = promoted.fileFor(proposed.field()).flatMap(file -> files.memoryText(teamSpaceId, file))
            .orElse("");
      MemoryText revised = Optional.of(current).filter(text -> !text.isEmpty()).map(MemoryText::new)
            .map(text -> text.adding(proposed.value())).orElseGet(() -> MemoryText.created(proposed));
      readable(name, revised.value());
      return new TeamFolderRevision(MEMORY + name.value(), current, revised.value());
   }

   /**
    * The dictionary of the team space with this value added as its last line
    * (E4.7): a CSV line, or a YAML list item written like its last one. Only the
    * added line is checked: a value blank, longer than a memory value or holding a
    * control character is {@code DictionaryNotReadable}. The current text is kept
    * byte for byte, a blank line or a mixed line ending included, so the pull
    * request shows only the added line; the revised dictionary must read as a
    * generation reads it, else {@code DictionaryNotReadable}.
    */
   public TeamFolderRevision dictionaryValue(TeamSpaceId teamSpaceId, String dictionary, String value) {
      if (dictionary == null || dictionary.isBlank()) {
         throw new DictionaryNotFound(String.valueOf(dictionary));
      }
      DictionaryName name = new DictionaryName(dictionary);
      String current = files.dictionaryText(teamSpaceId, name).orElseThrow(() -> new DictionaryNotFound(dictionary));
      MemoryValue added = MemoryValue.named(value).orElseThrow(() -> new DictionaryNotReadable(name));
      DictionaryText revised = new DictionaryText(current).adding(name, added);
      files.readDictionary(name, revised.value());
      return new TeamFolderRevision(DICTIONARIES + name.value(), current, revised.value());
   }

   /**
    * The configuration of the team space with the settings given (PRD §19, §10):
    * its pull request language ({@code PrLanguageNotSupported} unless {@code fr}
    * or {@code en}) and the retention of its traffic ({@code RetentionDaysInvalid}
    * outside 1 to 30 days), only their lines changed; a setting left out keeps its
    * line. The revised text is read back as Foundry reads it at run time: unless
    * it is one YAML document whose language and retention are the ones intended
    * (the given ones, the others as they were), it is
    * {@code ConfigurationNotEditable} and nothing is prepared.
    */
   public TeamFolderRevision spaceSettings(TeamSpaceId teamSpaceId, Optional<String> language,
         Optional<String> retentionDays) {
      ConfigurationText current = new ConfigurationText(
            files.configurationText(teamSpaceId).orElseThrow(ConfigurationNotFound::new));
      Optional<PrLanguage> newLanguage = language.map(PrLanguage::new);
      Optional<RetentionDays> newRetention = retentionDays.map(RetentionDays::written);
      ConfigurationText languaged = newLanguage.map(current::withLanguage).orElse(current);
      ConfigurationText revised = newRetention.map(languaged::withRetention).orElse(languaged);
      ConfiguredSettings before = files.readConfiguration(current.value());
      ConfiguredSettings after = files.readConfiguration(revised.value());
      boolean intended = after.singleDocument()
            && after.language().equals(newLanguage.map(PrLanguage::code).or(before::language))
            && after.retentionWritten().equals(newRetention.map(RetentionDays::text).or(before::retentionWritten));
      if (!intended) {
         throw new ConfigurationNotEditable();
      }
      return new TeamFolderRevision(CONFIGURATION, current.value(), revised.value());
   }

   private void readable(DictionaryName name, String text) {
      try {
         files.readDictionary(name, text);
      } catch (DictionaryNotReadable unreadable) {
         throw new MemoryFileNotReadable(name);
      }
   }

   /** Where a memory revision reads the promoted files and the learned values. */
   private record TeamMemorySource(Function<TeamSpaceId, List<TeamDictionary>> promoted, MemoryJournal journal) {
   }

}
