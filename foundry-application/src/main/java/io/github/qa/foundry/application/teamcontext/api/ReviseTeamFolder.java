package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ConfidenceThreshold;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import io.github.qa.foundry.domain.teamcontext.DictionaryName;
import io.github.qa.foundry.domain.teamcontext.DictionaryNotFound;
import io.github.qa.foundry.domain.teamcontext.DictionaryText;

/**
 * Published query: a file of a team space's folder revised by an edit, a
 * dictionary or the confidence threshold (E5.3). An edit a generation could not
 * read is refused: a blank line of a dictionary ({@code DictionaryLineEmpty}),
 * a dictionary of another shape ({@code DictionaryNotReadable}), a threshold
 * out of its range ({@code ConfidenceThresholdInvalid}); a dictionary the team
 * space does not have is {@code DictionaryNotFound} (§11 Isolation). It writes
 * nothing.
 */
public final class ReviseTeamFolder {
   private static final String DICTIONARIES = ".foundry/dictionaries/";
   private static final String CONFIGURATION = ".foundry/config.yaml";

   private final TeamFolderFiles files;

   public ReviseTeamFolder(TeamFolderFiles files) {
      this.files = files;
   }

   /** The dictionary of the team space with this edited text. */
   public TeamFolderRevision dictionary(TeamSpaceId teamSpaceId, String dictionary, String text) {
      DictionaryName name = new DictionaryName(dictionary);
      String current = files.dictionaryText(teamSpaceId, name).orElseThrow(() -> new DictionaryNotFound(name));
      new DictionaryText(text).checkedFor(name);
      files.readDictionary(name, text);
      return new TeamFolderRevision(DICTIONARIES + name.value(), current, text);
   }

   /**
    * The configuration of the team space with this confidence threshold, only the
    * threshold's line changed.
    */
   public TeamFolderRevision confidenceThreshold(TeamSpaceId teamSpaceId, String threshold) {
      ConfigurationText current = new ConfigurationText(files.configurationText(teamSpaceId));
      ConfigurationText revised = current.withThreshold(ConfidenceThreshold.written(threshold));
      return new TeamFolderRevision(CONFIGURATION, current.value(), revised.value());
   }
}
