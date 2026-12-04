package io.github.qa.foundry.domain.design;

import java.util.Arrays;
import java.util.Locale;
import java.util.Optional;

/**
 * How an existing contract is updated to its traffic (E2.13): its documented
 * operations only, the default, or the observed operations it does not document
 * added too.
 */
public enum ContractUpdateMode {
   DOCUMENTED_ONLY, ADD_NEW;

   /** The mode as written: {@code documented-only}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** The mode written so, none for any other text. */
   public static Optional<ContractUpdateMode> named(String identifier) {
      return Arrays.stream(values()).filter(mode -> mode.identifier().equals(identifier)).findFirst();
   }

   /** Whether the operations the contract does not document are added. */
   public boolean addsOperations() {
      return this == ADD_NEW;
   }
}
