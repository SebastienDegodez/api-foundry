package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/**
 * A test design technique (E1.2): designs the examples of one operation, zero
 * or more, each named with the technique's own prefix so that two techniques
 * never name two examples alike, each value resolved with the generation's
 * {@link ValueResolution} (E1.8). Pure and deterministic. The extension point
 * of {@link ExampleDesigner}: a new technique is one more implementation in its
 * list.
 */
public interface ExampleTechnique {
   Stream<Example> examplesOf(ContractOperation operation, ValueResolution resolution);
}
