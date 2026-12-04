package io.github.qa.foundry.domain.design;

/**
 * Whether the example a step of an existing Arazzo is given was already held by
 * the contract or designed by Foundry for the request (E3.8).
 */
public enum ExampleReuse {
   /** A named example of the contract: nothing new is proposed. */
   REUSED("reused"),
   /** A new example, proposed for review. */
   DESIGNED("designed");

   private final String code;

   ExampleReuse(String code) {
      this.code = code;
   }

   public String code() {
      return code;
   }
}
