package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.TeamFolderFiles;
import io.github.qa.foundry.domain.teamcontext.ConfigurationText;
import io.github.qa.foundry.domain.teamcontext.PrLanguage;
import io.github.qa.foundry.domain.teamcontext.PrLanguageNotSupported;
import io.github.qa.foundry.domain.teamcontext.RetentionDays;
import io.github.qa.foundry.domain.teamcontext.RetentionDaysInvalid;
import java.util.function.Consumer;

/**
 * Handles {@link RetrieveSpaceSettings}: reads the team space's own
 * {@code config.yaml} only (§11 Isolation) and writes nothing. A language or a
 * retention that is not one is given as written, marked not valid, so that it
 * can be fixed; absent, the defaults: {@code en} and 7 days (§11 Languages, §11
 * Données).
 */
public final class RetrieveSpaceSettingsHandler {
   private final TeamFolderFiles files;

   public RetrieveSpaceSettingsHandler(TeamFolderFiles files) {
      this.files = files;
   }

   public SpaceSettings handle(RetrieveSpaceSettings query) {
      ConfigurationText configuration = new ConfigurationText(files.configurationText(query.teamSpaceId()).orElse(""));
      String language = configuration.language().orElseGet(() -> PrLanguage.configured(null).code());
      String retention = configuration.retention().orElseGet(() -> RetentionDays.standard().text());
      return new SpaceSettings(language, valid(language, PrLanguage::new), retention,
            valid(retention, RetentionDays::written), RetentionDays.minimum(), RetentionDays.maximum());
   }

   private static boolean valid(String written, Consumer<String> check) {
      try {
         check.accept(written);
         return true;
      } catch (PrLanguageNotSupported | RetentionDaysInvalid invalid) {
         return false;
      }
   }
}
