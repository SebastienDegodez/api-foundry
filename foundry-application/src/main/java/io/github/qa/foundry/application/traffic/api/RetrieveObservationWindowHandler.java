package io.github.qa.foundry.application.traffic.api;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;

/**
 * Handles {@link RetrieveObservationWindow}: the retention of the team space, 7
 * days unless its team sets another (§11 Données), cut to what its log has kept
 * complete (E2.10): after a restart, on its first day or once the log forgot a
 * reception to stay within its bounds, the window is what was really observed.
 */
public final class RetrieveObservationWindowHandler {
   private final TeamTrafficSettings settings;
   private final ExchangeLog log;
   private final TrafficClock clock;

   public RetrieveObservationWindowHandler(TeamTrafficSettings settings, ExchangeLog log, TrafficClock clock) {
      this.settings = settings;
      this.log = log;
      this.clock = clock;
   }

   public ObservationWindow handle(RetrieveObservationWindow query) {
      return new ObservationWindow(settings.settingsOf(query.teamSpaceId()).retention().window(clock.now(),
            log.completeSince(query.teamSpaceId())));
   }
}
