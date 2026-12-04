package io.github.qa.foundry.domain.design;

/** Why a step is not grounded in the contract. */
public enum StepFlag {
   /** No step pattern matches the step, or the contract has not its operation. */
   NO_OPERATION("NoOperation"),
   /** The operation declares no 2xx response. */
   NO_SUCCESS_RESPONSE("NoSuccessResponse"),
   /** A captured value of an enumerated field is not one of its values. */
   CRITERION_OUTSIDE_CONTRACT("CriterionOutsideContract"),
   /** A path parameter no link of an earlier step feeds. */
   UNCHAINED_PARAMETER("UnchainedParameter"),
   /** The operation has no named example Foundry may name. */
   NO_EXAMPLE("NoExample"),
   /**
    * No named example agrees with the criteria and the earlier steps' examples.
    */
   NO_COHERENT_EXAMPLE("NoCoherentExample"),
   /** The step is longer than a step may be. */
   STEP_TOO_LONG("StepTooLong"),
   /** The scenario has more steps than a workflow may hold. */
   TOO_MANY_STEPS("TooManySteps");

   private final String code;

   StepFlag(String code) {
      this.code = code;
   }

   public String code() {
      return code;
   }
}
