package io.github.qa.foundry.domain.design;

import java.util.Map;
import java.util.Optional;

/**
 * A declared response: status as text, media type, schema and declared examples
 * by name, as JSON text, in contract order.
 */
public record ResponseSpec(String status, String mediaType, SchemaSpec schema, Map<String, String> declaredExamples) {

   public boolean isSuccess() {
      return status.startsWith("2");
   }

   public Optional<String> firstDeclaredExample() {
      return declaredExamples.values().stream().findFirst();
   }
}
