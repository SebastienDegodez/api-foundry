package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The operations of the contract and the source description of the Arazzo it
 * stands for ({@link ArazzoSources}): a step qualified by another names none.
 */
record SourcedOperations(WorkflowOperations operations, Optional<String> source) {
   /** The operation of the contract the step names, if it names one. */
   Optional<WorkflowOperation> named(WrittenOperation written) {
      if (written.source().filter(named -> source.filter(named::equals).isEmpty()).isPresent()) {
         return Optional.empty();
      }
      return written.in(operations);
   }

   /** What a {@code NoOperation} flag names. */
   String detail(WrittenOperation written) {
      return written.detail(source);
   }
}
