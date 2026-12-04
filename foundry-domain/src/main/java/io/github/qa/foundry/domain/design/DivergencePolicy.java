package io.github.qa.foundry.domain.design;

/**
 * How a team treats each rule (E2.6) and updates its contracts (E2.13).
 */
public record DivergencePolicy(RuleTreatments treatments, ContractUpdateMode update) {
   public static DivergencePolicy standard() {
      return new DivergencePolicy(RuleTreatments.standard(), ContractUpdateMode.DOCUMENTED_ONLY);
   }
}
