package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import java.time.Instant;

/**
 * Handles {@link ForgetExpiredTraffic}: each team space the log keeps traffic
 * for forgets what is older than its own retention (§11 Données, H3).
 */
public final class ForgetExpiredTrafficHandler {
   private final TeamTrafficSettings settings;
   private final ExchangeLog log;
   private final TrafficClock clock;

   public ForgetExpiredTrafficHandler(TeamTrafficSettings settings, ExchangeLog log, TrafficClock clock) {
      this.settings = settings;
      this.log = log;
      this.clock = clock;
   }

   public void handle(ForgetExpiredTraffic command) {
      Instant now = clock.now();
      log.teamSpaces().forEach(
            teamSpace -> log.forgetBefore(teamSpace, settings.settingsOf(teamSpace).retention().oldestKept(now)));
   }
}
