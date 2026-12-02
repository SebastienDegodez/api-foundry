package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Arrays;
import java.util.Optional;

/**
 * The technique that produced an example (E1.2): nominal, boundary values,
 * equivalence partitions; each catalogue technique runs version 1 of its
 * algorithm until team configuration exists (E1.12). Later techniques (declared
 * errors) add values.
 */
public enum Technique {
   NOMINAL("nominal", null), BOUNDARY_VALUES("boundary-values",
         new AlgorithmRef("boundary.values", 1)), EQUIVALENCE_PARTITIONS("equivalence-partitions",
               new AlgorithmRef("equivalence.partitions", 1));

   private final String text;
   private final AlgorithmRef algorithm;

   Technique(String text, AlgorithmRef algorithm) {
      this.text = text;
      this.algorithm = algorithm;
   }

   /** The technique of that code; refused with {@link TechniqueNotSupported}. */
   public static Technique withText(String text) {
      return Arrays.stream(values()).filter(technique -> technique.text.equals(text)).findFirst()
            .orElseThrow(() -> new TechniqueNotSupported(text));
   }

   /** The technique's code, also the name of the nominal example. */
   public String text() {
      return text;
   }

   /** The catalogue algorithm the technique runs, when it runs one. */
   public Optional<AlgorithmRef> algorithm() {
      return Optional.ofNullable(algorithm);
   }
}
