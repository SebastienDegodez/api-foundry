package io.github.qa.foundry.domain.traffic;

import java.time.Duration;
import java.time.Instant;
import java.util.Optional;

/**
 * How long a team space keeps the traffic it received: 7 days unless the team
 * sets another number of days, at least one (§11 Données, PO answer of
 * 2026-11-15).
 */
public record RetentionPeriod(Duration duration) {
   private static final long DEFAULT_DAYS = 7;

   public static RetentionPeriod defaultPeriod() {
      return ofDays(DEFAULT_DAYS);
   }

   /** That many days; refused with {@link RetentionPeriodInvalid} under one. */
   public static RetentionPeriod ofDays(long days) {
      if (days < 1) {
         throw new RetentionPeriodInvalid(days);
      }
      return new RetentionPeriod(Duration.ofDays(days));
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
      return completeSince.map(since -> Duration.between(since, now)).filter(span -> !span.isNegative())
            .map(span -> span.compareTo(duration) < 0 ? span : duration).orElse(Duration.ZERO);
   }

   /** The oldest reception still kept at that moment. */
   public Instant oldestKept(Instant now) {
      return now.minus(duration);
   }
}
