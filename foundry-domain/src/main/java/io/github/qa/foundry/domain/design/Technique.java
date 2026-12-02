package io.github.qa.foundry.domain.design;

/**
 * The technique that produced an example (E1.2, E1.17). Later techniques
 * (boundaries, partitions) add values.
 */
public enum Technique {
   NOMINAL("nominal"), DECLARED_ERROR("declared-error"), CONSTRAINT_NEGATIVE("constraint-negative");

   private final String text;

   Technique(String text) {
      this.text = text;
   }

   /** The technique's name, as the review shows it. */
   public String text() {
      return text;
   }
}
