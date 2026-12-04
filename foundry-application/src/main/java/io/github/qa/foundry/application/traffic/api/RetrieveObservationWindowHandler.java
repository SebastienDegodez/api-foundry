package io.github.qa.foundry.application.traffic.api;

import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;

/**
 * Handles {@link RetrieveObservationWindow}: the retention of the team space, 7
 * days unless its team sets another (§11 Données).
 */
public final class RetrieveObservationWindowHandler {
   private final TeamTrafficSettings settings;

   public RetrieveObservationWindowHandler(TeamTrafficSettings settings) {
      this.settings = settings;
   }

   public ObservationWindow handle(RetrieveObservationWindow query) {
      return new ObservationWindow(settings.settingsOf(query.teamSpaceId()).retention().days());
   }
}
