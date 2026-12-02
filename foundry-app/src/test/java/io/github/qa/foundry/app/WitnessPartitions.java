package io.github.qa.foundry.app;

import io.github.qa.foundry.domain.design.DesignAlgorithm;
import io.github.qa.foundry.domain.design.DesignedValue;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;

/**
 * Witness plugin of the start-up test: an enterprise algorithm that declares
 * {@code equivalence.partitions v1}, like the built-in one.
 */
public final class WitnessPartitions implements DesignAlgorithm {
   @Override
   public AlgorithmRef reference() {
      return new AlgorithmRef("equivalence.partitions", 1);
   }

   @Override
   public List<DesignedValue> values(SchemaSpec field) {
      return List.of();
   }
}
