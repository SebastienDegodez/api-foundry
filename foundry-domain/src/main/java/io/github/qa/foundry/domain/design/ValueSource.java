package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.stream.Stream;

/**
 * One rank of the value resolution of PRD §9: the value it gives a field, if
 * any, with its origin. Pure: what a source needs (a seed, a dictionary, a
 * scenario) is given to it when the chain is built. Later ranks (Gherkin #18,
 * dictionary #55, memory, AI) implement it.
 */
public interface ValueSource {
   ValueRank rank();

   Optional<ResolvedValue> valueOf(ValueField field);

   /**
    * Its other values for the field, for a path parameter whose first value
    * another example of its operation already took (PRD §5); none by default.
    */
   default Stream<ResolvedValue> alternativesOf(ValueField field) {
      return Stream.empty();
   }
}
