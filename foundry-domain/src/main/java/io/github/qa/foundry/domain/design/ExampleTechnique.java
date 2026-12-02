package io.github.qa.foundry.domain.design;

import java.util.stream.Stream;

/**
 * A test design technique (E1.2): designs the examples of one operation, zero
 * or more, each named with the technique's own prefix so that two techniques
 * never name two examples alike. Pure and deterministic. The extension point of
 * {@link ExampleDesigner}: a new technique is one more implementation in its
 * list.
 */
public interface ExampleTechnique {
   Stream<Example> examplesOf(ContractOperation operation);
}
