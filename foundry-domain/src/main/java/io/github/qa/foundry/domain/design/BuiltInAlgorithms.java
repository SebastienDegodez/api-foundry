package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;

/**
 * The eight algorithms Foundry brings (E1.12, PRD §8), in the order the Context
 * screen lists them: those the design techniques run, those that name, read and
 * classify, and the one that groups traffic. A company adds its own to the
 * catalogue ({@link AlgorithmCatalog}) without recompiling.
 */
public final class BuiltInAlgorithms {
   private BuiltInAlgorithms() {
   }

   public static List<AlgorithmRef> references() {
      return List.of(Technique.EQUIVALENCE_PARTITIONS.algorithm().orElseThrow(),
            Technique.BOUNDARY_VALUES.algorithm().orElseThrow(), Technique.STATE_TRANSITIONS.algorithm().orElseThrow(),
            FormatGenerators.ALGORITHM, PathNamingV2.REFERENCE, SchemaInferenceV1.REFERENCE, DivergenceRule.ALGORITHM,
            Technique.TRAFFIC.algorithm().orElseThrow());
   }
}
