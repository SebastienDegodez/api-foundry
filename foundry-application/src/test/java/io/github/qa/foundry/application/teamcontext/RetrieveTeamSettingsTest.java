package io.github.qa.foundry.application.teamcontext;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSettings;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSettingsHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamSettings;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The settings of a team space come from its own configuration (teamcontext.md
 * slice T3): no acceptance criterion of story #32 reads them.
 */
class RetrieveTeamSettingsTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId CLAIMS = new TeamSpaceId("claims-team");

   private final InMemoryTeamFolder teamFolder = new InMemoryTeamFolder();
   private final RetrieveTeamSettingsHandler retrieveSettings = new RetrieveTeamSettingsHandler(teamFolder);

   @Test
   void showsTheTeamSpaceItsSeedAndItsPrLanguage() {
      teamFolder.configure(PAYMENTS, "4211");
      teamFolder.configure(CLAIMS, "77");

      assertEquals(new TeamSettings("payments-team", Optional.of("4211"), "fr", "complete"),
            retrieveSettings.handle(new RetrieveTeamSettings(PAYMENTS)));
   }

   @Test
   void showsNoSeedWhenTheConfigurationHasNone() {
      teamFolder.configureWithoutSeed(PAYMENTS);

      assertEquals(Optional.empty(), retrieveSettings.handle(new RetrieveTeamSettings(PAYMENTS)).seed());
   }
}
