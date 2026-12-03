package io.github.qa.foundry.domain.traffic;

/**
 * What a team space sets for the traffic it receives: where the bodies are read
 * (E2.2) and how long the traffic is kept (§11 Données).
 */
public record TrafficSettings(BodyAttributes bodies, RetentionPeriod retention) {
   /** OpenTelemetry's body attributes, kept 7 days. */
   public static TrafficSettings standard() {
      return new TrafficSettings(BodyAttributes.standard(), RetentionPeriod.defaultPeriod());
   }
}
