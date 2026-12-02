package io.github.qa.foundry.domain.design;

/**
 * How a scenario is linked to its operation, from the strongest to the weakest
 * (PRD §14, E1.3): its {@code @operation} tag, a scenario reference of
 * {@code .foundry/mappings.yaml}, a reusable step pattern.
 */
public enum LinkOrigin {
   TAG("tag"), REFERENCE("reference"), PATTERN("pattern");

   private final String text;

   LinkOrigin(String text) {
      this.text = text;
   }

   public String text() {
      return text;
   }
}
