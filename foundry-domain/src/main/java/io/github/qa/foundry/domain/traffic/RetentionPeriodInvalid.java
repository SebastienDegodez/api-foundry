package io.github.qa.foundry.domain.traffic;

/**
 * A retention of received traffic under one day or over thirty (§11 Données,
 * H3).
 */
public final class RetentionPeriodInvalid extends IllegalArgumentException {
   public RetentionPeriodInvalid(long days) {
      super("Received traffic is kept from 1 to 30 days, not " + days);
   }
}
