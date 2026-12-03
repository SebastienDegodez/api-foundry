package io.github.qa.foundry.infrastructure.persistence.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.traffic.Exchanges;
import io.github.qa.foundry.domain.traffic.IgnoredSpans;
import io.github.qa.foundry.domain.traffic.Reception;
import io.github.qa.foundry.domain.traffic.ReceivedTraffic;
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/** The exchange log kept per team space in the replica's memory (§11). */
class InMemoryExchangeLogTest {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final Instant NOW = Instant.parse("2026-12-03T14:02:00Z");

   @Test
   void keepsEachTeamSpaceApartForgetsTheOldestBeyondItsLimitAndBeforeARetention() {
      InMemoryExchangeLog log = new InMemoryExchangeLog(2);
      log.append(PAYMENTS, received(NOW.minusSeconds(30), 1));
      log.append(PAYMENTS, received(NOW.minusSeconds(20), 2));
      log.append(PAYMENTS, received(NOW.minusSeconds(10), 3));

      assertEquals(5, log.history(PAYMENTS).ignoredCount());
      log.forgetBefore(PAYMENTS, NOW.minusSeconds(15));
      assertEquals(3, log.history(PAYMENTS).ignoredCount());
      assertEquals(Optional.empty(), log.history(new TeamSpaceId("claims-team")).lastReceivedAt());
      log.forgetBefore(new TeamSpaceId("claims-team"), NOW);
   }

   private static ReceivedTraffic received(Instant at, int ignored) {
      return new ReceivedTraffic(at, new Reception(new Exchanges(List.of()), new IgnoredSpans(ignored)));
   }
}
