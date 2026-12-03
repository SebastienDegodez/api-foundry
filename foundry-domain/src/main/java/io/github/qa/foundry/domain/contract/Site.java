package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * The place of a contract a finding points to, by name (E1.9): an operation
 * written {@code VERB /path}, or a component written as its JSON pointer.
 */
public record Site(String name, SiteKind kind) {
   public Site {
      if (name.isBlank()) {
         throw new IllegalArgumentException("A site needs a name");
      }
   }

   /** The operation of this key. */
   public static Site operation(OperationKey operation) {
      return new Site(operation.value(), SiteKind.OPERATION);
   }

   /**
    * The component of this JSON pointer ({@code #/components/schemas/Payment}).
    */
   public static Site component(String pointer) {
      return new Site(pointer, SiteKind.COMPONENT);
   }

   public boolean isOperation() {
      return kind == SiteKind.OPERATION;
   }
}
