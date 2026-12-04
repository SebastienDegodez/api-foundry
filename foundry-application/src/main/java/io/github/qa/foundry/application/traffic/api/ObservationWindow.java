package io.github.qa.foundry.application.traffic.api;

import java.time.Duration;

/**
 * Published language: how long the traffic a team space keeps covers, hence the
 * window of what it observed (E2.10, E2.18, §11 Données): its retention, or
 * less when that traffic is complete only since later; nothing without any.
 */
public record ObservationWindow(Duration observed) {
   /** Its whole days. */
   public long days() {
      return observed.toDays();
   }

   /** Its whole hours. */
   public long hours() {
      return observed.toHours();
   }
}
