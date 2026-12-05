package io.github.qa.foundry.domain.traffic;

import java.time.Duration;
import java.time.Instant;
import java.util.Optional;

/**
 * How long a team space keeps the traffic it received: 7 days unless the team
 * sets another number of days, from 1 to 30, the bound its Settings screen
 * proposes (§11 Données, H3, PO answer of 2026-11-15).
 */
public record RetentionPeriod(Duration duration) {
   private static final long DEFAULT_DAYS = 7;
   private static final long FEWEST_DAYS = 1;
   private static final long MOST_DAYS = 30;

   public static RetentionPeriod defaultPeriod() {
      return ofDays(DEFAULT_DAYS);
   }

   /**
    * That many days; refused with {@link RetentionPeriodInvalid} under one or over
    * thirty.
    */
   public static RetentionPeriod ofDays(long days) {
      if (!allows(days)) {
         throw new RetentionPeriodInvalid(days);
      }
      return new RetentionPeriod(Duration.ofDays(days));
   }

   /** Whether a team space may keep its traffic that many days: 1 to 30. */
   public static boolean allows(long days) {
      return days >= FEWEST_DAYS && days <= MOST_DAYS;
   }

   public long days() {
      return duration.toDays();
   }

   /**
    * How long the traffic kept at that moment covers (E2.10, E2.18): the
    * retention, or less when what is kept is complete only since a later moment,
    * after a restart, a team space's first export or a reception forgotten to stay
    * within the log's bounds; nothing when nothing is kept.
    */
   public Duration window(Instant now, Optional<Instant> completeSince) {
      return completeSince.filter(since -> !since.isAfter(now))
            .map(since -> since.isAfter(oldestKept(now)) ? Duration.between(since, now) : duration)
            .orElse(Duration.ZERO);
   }

   /** The oldest reception still kept at that moment. */
   public Instant oldestKept(Instant now) {
      return now.minus(duration);
   }
}
