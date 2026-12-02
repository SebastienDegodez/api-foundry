package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.stream.Stream;

/**
 * {@code boundary.values v1} (PRD §8): for each declared minimum or maximum,
 * the bound itself and the value just outside it; for each declared minLength
 * or maxLength, a string of that length and one of a character more outside it.
 * Equal values appear once; no bound, no value.
 */
public final class BoundaryValuesV1 implements DesignAlgorithm {
   private static final AlgorithmRef ALGORITHM = new AlgorithmRef("boundary.values", 1);

   @Override
   public AlgorithmRef reference() {
      return ALGORITHM;
   }

   @Override
   public List<DesignedValue> values(SchemaSpec field) {
      SchemaConstraints constraints = field.constraints();
      return Stream
            .concat(constraints.range().boundaryValues().stream(), constraints.length().boundaryValues().stream())
            .distinct().toList();
   }
}
