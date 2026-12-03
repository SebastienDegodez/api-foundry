package io.github.qa.foundry.application.traffic.query;

import io.github.qa.foundry.application.traffic.port.ExchangeLog;
import io.github.qa.foundry.application.traffic.port.TeamTrafficSettings;
import io.github.qa.foundry.application.traffic.port.TrafficClock;
import io.github.qa.foundry.application.traffic.port.TrafficTokens;
import io.github.qa.foundry.domain.traffic.Exchanges;
import io.github.qa.foundry.domain.traffic.TrafficHistory;
import io.github.qa.foundry.domain.traffic.TrafficSettings;
import io.github.qa.foundry.domain.traffic.TrafficToken;

/**
 * Handles {@link SummarizeTrafficReception}: this team space's reception report
 * over what its retention keeps, and how it reads its traffic; its token only
 * masked (E2.7, §11 Isolation); whether its reception is switched off (E2.5).
 */
public final class SummarizeTrafficReceptionHandler {
   private final ExchangeLog log;
   private final TeamTrafficSettings settings;
   private final TrafficTokens tokens;
   private final TrafficClock clock;

   public SummarizeTrafficReceptionHandler(ExchangeLog log, TeamTrafficSettings settings, TrafficTokens tokens,
         TrafficClock clock) {
      this.log = log;
      this.settings = settings;
      this.tokens = tokens;
      this.clock = clock;
   }

   public TrafficReceptionSummary handle(SummarizeTrafficReception query) {
      TrafficSettings teamSettings = settings.settingsOf(query.teamSpaceId());
      TrafficHistory history = log.history(query.teamSpaceId())
            .keptSince(teamSettings.retention().oldestKept(clock.now()));
      Exchanges exchanges = history.exchanges();
      return new TrafficReceptionSummary(history.lastReceivedAt(), exchanges.count(), history.ignoredCount(),
            exchanges.incompleteCount(), tokens.tokenOf(query.teamSpaceId()).map(TrafficToken::masked),
            teamSettings.bodies().request().names(), teamSettings.bodies().response().names(),
            teamSettings.retention().days(), !settings.receptionOf(query.teamSpaceId()).receives());
   }
}
