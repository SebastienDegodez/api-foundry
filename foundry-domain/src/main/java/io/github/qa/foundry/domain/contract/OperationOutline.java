package io.github.qa.foundry.domain.contract;

/**
 * One operation of a contract outline (E1.9, E1.18): where it is declared and
 * what it declares.
 */
public record OperationOutline(Location location, OperationDeclaration declaration) {
   /** An operation without trait: no security rule reads it. */
   public OperationOutline(Location location, DeclaredResponses responses) {
      this(location, new OperationDeclaration(responses, OperationTraits.none()));
   }

   public DeclaredResponses responses() {
      return declaration.responses();
   }

   public boolean has(OperationTrait trait) {
      return declaration.traits().has(trait);
   }
}
