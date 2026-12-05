package io.github.qa.foundry.domain.proposal;

/**
 * What a pull request that belongs to no proposal changes in a contract file
 * (E1.9, E2.10): its correction after an audit, or its update to the traffic.
 */
public enum ContractChange {
   CORRECTION("correction"), UPDATE("update");

   private final String text;

   ContractChange(String text) {
      this.text = text;
   }

   /**
    * The code the journal and the screens write: {@code correction},
    * {@code update}.
    */
   public String text() {
      return text;
   }

   /** The change of that code; refused when it is neither. */
   public static ContractChange withText(String text) {
      for (ContractChange change : values()) {
         if (change.text.equals(text)) {
            return change;
         }
      }
      throw new IllegalArgumentException("Not a contract change: " + text);
   }
}
