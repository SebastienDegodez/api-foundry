package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;

/**
 * The technique that produced an example, and the code a person selects (E1.2):
 * nominal, declared errors and the negatives of their constraints (E1.17),
 * boundary values, equivalence partitions. Each catalogue technique runs
 * version 1 of its algorithm until team configuration exists (E1.12).
 * {@code declared-error} and {@code constraint-negative} select the same
 * technique: the declared error responses, the validation one receiving the
 * negatives. {@code gherkin} is the technique of the examples a linked Gherkin
 * scenario produces (E1.3): no code selects it, the scenarios do.
 */
public enum Technique {
   NOMINAL("nominal", null), DECLARED_ERROR("declared-error", null), CONSTRAINT_NEGATIVE("constraint-negative",
         null), BOUNDARY_VALUES("boundary-values", new AlgorithmRef("boundary.values", 1)), EQUIVALENCE_PARTITIONS(
               "equivalence-partitions", new AlgorithmRef("equivalence.partitions", 1)), GHERKIN("gherkin", null);

   private final String text;
   private final AlgorithmRef algorithm;

   Technique(String text, AlgorithmRef algorithm) {
      this.text = text;
      this.algorithm = algorithm;
   }

   /**
    * The techniques run when none is selected: nominal, then the declared errors
    * and their negatives. Boundary values and partitions run only when selected.
    */
   public static List<Technique> standard() {
      return List.of(NOMINAL, DECLARED_ERROR);
   }

   /** The technique of that code; refused with {@link TechniqueNotSupported}. */
   public static Technique withText(String text) {
      return Arrays.stream(values()).filter(technique -> technique != GHERKIN && technique.text.equals(text))
            .findFirst().orElseThrow(() -> new TechniqueNotSupported(text));
   }

   /** The technique's code, as the review shows it. */
   public String text() {
      return text;
   }

   /** The catalogue algorithm the technique runs, when it runs one. */
   public Optional<AlgorithmRef> algorithm() {
      return Optional.ofNullable(algorithm);
   }
}
