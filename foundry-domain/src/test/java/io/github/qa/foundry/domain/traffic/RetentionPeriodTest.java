package io.github.qa.foundry.domain.traffic;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.teamcontext.RetentionDays;
import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The window the traffic kept covers (E2.10, E2.18): never longer than what was
 * observed, so that « not observed for 7 days » is never claimed after a
 * restart or on a team space's first day.
 */
class RetentionPeriodTest {
   private static final Instant NOW = Instant.parse("2026-12-04T09:00:00Z");
   private static final RetentionPeriod WEEK = RetentionPeriod.defaultPeriod();

   @Test
   void aTeamSpaceKeepsItsTrafficFromOneToThirtyDays() {
      assertEquals(List.of(1L, 30L), List.of(RetentionPeriod.ofDays(1).days(), RetentionPeriod.ofDays(30).days()));
      assertEquals("Received traffic is kept from 1 to 30 days, not 31",
            assertThrows(RetentionPeriodInvalid.class, () -> RetentionPeriod.ofDays(31)).getMessage());
      assertThrows(RetentionPeriodInvalid.class, () -> RetentionPeriod.ofDays(0));
   }

   @Test
   void theReceptionKeepsWhatTheSettingsScreenProposesAndNothingElse() {
      assertEquals(List.of(true, true, false, false),
            List.of(RetentionPeriod.allows(RetentionDays.minimum()), RetentionPeriod.allows(RetentionDays.maximum()),
                  RetentionPeriod.allows(RetentionDays.minimum() - 1),
                  RetentionPeriod.allows(RetentionDays.maximum() + 1)));
   }

   @Test
   void theWindowIsTheRetentionWhenTheTrafficIsCompleteSinceLonger() {
      assertEquals(List.of(Duration.ofDays(7), Duration.ofDays(7)),
            List.of(WEEK.window(NOW, Optional.of(NOW.minus(Duration.ofDays(9)))),
                  WEEK.window(NOW, Optional.of(NOW.minus(Duration.ofDays(7))))));
   }

   @Test
   void theWindowIsWhatWasObservedWhenTheTrafficIsCompleteOnlySinceLater() {
      assertEquals(Duration.ofHours(50), WEEK.window(NOW, Optional.of(NOW.minus(Duration.ofHours(50)))));
   }

   @Test
   void withoutAnyTrafficOrWithAMomentToComeTheWindowIsNothing() {
      assertEquals(List.of(Duration.ZERO, Duration.ZERO, Duration.ZERO), List.of(WEEK.window(NOW, Optional.empty()),
            WEEK.window(NOW, Optional.of(NOW.plusSeconds(1))), WEEK.window(NOW, Optional.of(NOW))));
   }

   @Test
   void theFirstReceptionKeptOpensTheHistory() {
      Reception none = new Reception(new Exchanges(List.of()), new IgnoredSpans(0));
      TrafficHistory history = new TrafficHistory(List.of(new ReceivedTraffic(NOW, none),
            new ReceivedTraffic(NOW.minusSeconds(60), none), new ReceivedTraffic(NOW.plusSeconds(60), none)));

      assertEquals(List.of(Optional.of(NOW.minusSeconds(60)), Optional.empty()),
            List.of(history.firstReceivedAt(), TrafficHistory.empty().firstReceivedAt()));
   }
}
