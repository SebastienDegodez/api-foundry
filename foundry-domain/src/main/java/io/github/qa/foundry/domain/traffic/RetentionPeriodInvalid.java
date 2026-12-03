package io.github.qa.foundry.domain.traffic;

/** A retention of received traffic shorter than one day (§11 Données). */
public final class RetentionPeriodInvalid extends IllegalArgumentException {
   public RetentionPeriodInvalid(long days) {
      super("Received traffic is kept at least one day, not " + days);
   }
}
