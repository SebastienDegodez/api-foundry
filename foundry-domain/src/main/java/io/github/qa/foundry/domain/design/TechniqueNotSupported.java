package io.github.qa.foundry.domain.design;

/** Refusal of a technique code Foundry does not know. */
public final class TechniqueNotSupported extends RuntimeException {
   private final String technique;

   public TechniqueNotSupported(String technique) {
      super("TechniqueNotSupported");
      this.technique = technique;
   }

   public String technique() {
      return technique;
   }
}
