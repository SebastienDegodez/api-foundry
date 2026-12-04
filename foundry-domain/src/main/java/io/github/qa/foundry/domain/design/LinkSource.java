package io.github.qa.foundry.domain.design;

/**
 * Where a link a workflow chains comes from (E3.4), in the order a step tries
 * them: the contract's {@code links}, the team's dictionary, the
 * {@code Location} header the traffic shows.
 */
public enum LinkSource {
   CONTRACT("contract"), DICTIONARY("dictionary"), LOCATION("location");

   private final String code;

   LinkSource(String code) {
      this.code = code;
   }

   /** As the read model writes it: {@code location}. */
   public String code() {
      return code;
   }
}
