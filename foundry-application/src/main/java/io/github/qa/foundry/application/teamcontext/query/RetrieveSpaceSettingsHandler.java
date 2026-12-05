package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.ConfiguredSettings;
import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.RetentionDays;
import io.github.qa.foundry.domain.teamcontext.RetentionDaysInvalid;
import java.util.Optional;

/**
 * Handles {@link RetrieveSpaceSettings}: reads the team space's own
 * {@code config.yaml} only (§11 Isolation), as Foundry reads it at run time,
 * and writes nothing. Absent, the defaults: {@code en} and 7 days (§11
 * Languages, §11 Données). A language that is not one, or a retention that is
 * not a whole number of days from 1 to 30 (a quoted one included: the reception
 * keeps 7 days then), is given as written, marked not valid, so that it can be
 * fixed.
 */
public final class RetrieveSpaceSettingsHandler {
   private final TeamFolderFiles files;

   public RetrieveSpaceSettingsHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public SpaceSettings handle(RetrieveSpaceSettings query) {
      ConfiguredSettings configured = files.configurationText(query.teamSpaceId()).map(files::readConfiguration)
            .orElseGet(ConfiguredSettings::unread);
      String language = configured.language().orElseGet(() -> PrLanguage.configured(null).code());
      String retention = configured.retentionWritten().orElseGet(() -> RetentionDays.standard().text());
      boolean retentionValid = configured.retentionWritten().isEmpty()
            || configured.retentionDays().filter(RetrieveSpaceSettingsHandler::withinBounds).isPresent();
      return new SpaceSettings(language, supported(language), retention, retentionValid, RetentionDays.minimum(),
            RetentionDays.maximum());
   }

   static boolean supported(String language) {
      try {
         return Optional.of(new PrLanguage(language)).isPresent();
      } catch (PrLanguageNotSupported unsupported) {
         return false;
      }
   }

   static boolean withinBounds(long days) {
      try {
         return new RetentionDays(days).days() == days;
      } catch (RetentionDaysInvalid outOfBounds) {
         return false;
      }
   }
}
