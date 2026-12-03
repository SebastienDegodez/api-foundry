package io.github.qa.foundry.domain.contract;

/**
 * A {@code $ref} replaced inside its own value (E1.9, E1.15): the reference as
 * written ({@code #/components/schemas/Adress} at line 24) and the pointer it
 * becomes ({@code #/components/schemas/Address}).
 */
public record ReferenceReplacement(Reference reference, String corrected) implements ContractEdit {
   public ReferenceReplacement {
      if (corrected.isBlank() || corrected.equals(reference.target())) {
         throw new IllegalArgumentException("A replacement changes the reference: " + corrected);
      }
   }

   @Override
   public Line line() {
      return reference.location().line();
   }
}
