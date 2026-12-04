package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * The success criteria of a step: the success status of its operation, then a
 * value of each enumerated field the step names.
 */
public record StepCriteria(SuccessStatus status, List<FieldCriterion> fields) {
   public StepCriteria {
      fields = List.copyOf(fields);
   }

   /** As Arazzo writes them: {@code $statusCode == 200}. */
   public List<String> conditions() {
      return Stream.concat(Stream.of("$statusCode == " + status.code()), fields.stream().map(FieldCriterion::condition))
            .toList();
   }
}
