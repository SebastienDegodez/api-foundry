package io.github.qa.foundry.application.feature.languages;

import io.github.qa.foundry.application.proposal.port.PullRequestLanguages;
import io.github.qa.foundry.domain.shared.Language;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.Map;

/**
 * Double of the team spaces' pull request languages: what each team space was
 * set to by the scenario.
 */
final class InMemoryPullRequestLanguages implements PullRequestLanguages {
   private final Map<TeamSpaceId, Language> languages = new HashMap<>();

   void set(TeamSpaceId teamSpaceId, Language language) {
      languages.put(teamSpaceId, language);
   }

   @Override
   public Language of(TeamSpaceId teamSpaceId) {
      Language language = languages.get(teamSpaceId);
      if (language == null) {
         throw new IllegalStateException("Langue des PR non réglée pour l'espace " + teamSpaceId.value());
      }
      return language;
   }
}
