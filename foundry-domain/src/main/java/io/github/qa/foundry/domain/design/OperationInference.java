package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What the calls of an operation gave: its node of the document, its fields.
 */
public record OperationInference(DocumentMapping node, List<InferredField> fields) {
   public OperationInference {
      fields = List.copyOf(fields);
   }
}
