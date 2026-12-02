package io.github.qa.foundry.domain.design;

/**
 * The technique that produced an example (E1.2): nominal, boundary values,
 * equivalence partitions. Later techniques (declared errors) add values.
 */
public enum Technique {
   NOMINAL("nominal"), BOUNDARY_VALUES("boundary-values"), EQUIVALENCE_PARTITIONS("equivalence-partitions");

   private final String text;

   Technique(String text) {
      this.text = text;
   }

   /** The technique's name, also the name of the example it produces. */
   public String text() {
      return text;
   }
}
