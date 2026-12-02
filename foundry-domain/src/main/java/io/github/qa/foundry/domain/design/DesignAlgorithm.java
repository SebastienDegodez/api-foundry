package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;

/**
 * A versioned algorithm of the catalogue (E1.12): for one field, the values to
 * try. Pure and deterministic. Implementations are declared explicitly in
 * {@code META-INF/services}.
 */
public interface DesignAlgorithm {
   AlgorithmRef reference();

   List<DesignedValue> values(SchemaSpec field);
}
