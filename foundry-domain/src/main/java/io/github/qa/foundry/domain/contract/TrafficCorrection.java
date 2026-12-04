package io.github.qa.foundry.domain.contract;

/**
 * One departure of the traffic from a contract and what its correction does
 * (E2.10, E2.13).
 */
public record TrafficCorrection(ContractDeparture departure, CorrectionVerdict verdict) {
   public boolean corrected() {
      return verdict.outcome() == CorrectionOutcome.CORRECTED;
   }
}
