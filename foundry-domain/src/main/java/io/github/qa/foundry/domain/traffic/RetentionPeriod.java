package io.github.qa.foundry.domain.traffic;

import java.time.Duration;
import java.time.Instant;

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

   /** The oldest reception still kept at that moment. */
   public Instant oldestKept(Instant now) {
      return now.minus(duration);
   }
}
