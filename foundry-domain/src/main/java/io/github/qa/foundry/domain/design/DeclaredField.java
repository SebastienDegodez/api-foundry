package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * What the contract declares of a field a divergence is about (E2.9): whether
 * its object requires it, its type, its format and at most
 * {@value #MOST_ENUMERATED} of its enumerated values.
 */
public record DeclaredField(boolean required, SchemaSpec schema) {
   static final int MOST_ENUMERATED = 10;

   /** Its type as the contract writes it; empty when it declares none. */
   public String type() {
      return Optional.ofNullable(schema.type().name()).orElse("");
   }

   /** Its format as the contract writes it; empty when it declares none. */
   public String format() {
      return schema.format().orElse("");
   }

   /** Its first enumerated values, each as JSON, in contract order. */
   public List<String> enumeration() {
      return schema.enumeration().first(MOST_ENUMERATED).stream().map(ExampleValue::json).toList();
   }
}
