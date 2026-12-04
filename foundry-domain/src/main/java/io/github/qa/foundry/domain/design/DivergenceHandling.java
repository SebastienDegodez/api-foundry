package io.github.qa.foundry.domain.design;

/**
 * What a team's {@code .foundry/config.yaml} sets for its divergences (E2.6,
 * E2.10, E2.13, PRD §10): the modes, the rule treatments and the update mode.
 */
public record DivergenceHandling(DivergenceModes modes, DivergencePolicy policy) {
   /** What a team that sets nothing gets: alert then PR by hand (§14). */
   public static DivergenceHandling standard() {
      return new DivergenceHandling(DivergenceModes.standard(), DivergencePolicy.standard());
   }
}
