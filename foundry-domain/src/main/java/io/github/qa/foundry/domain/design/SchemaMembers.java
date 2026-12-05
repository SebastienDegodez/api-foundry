package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The members of a schema: the properties of an object, the items of an array.
 */
public record SchemaMembers(Properties properties, Optional<SchemaSpec> items) {
   public static SchemaMembers none() {
      return new SchemaMembers(Properties.none(), Optional.empty());
   }

   List<RequestField> bodyFields(FieldPath path) {
      return properties.bodyFields(path);
   }

   /** The scalar properties it always carries, nested ones included. */
   List<RequestField> requiredBodyFields(FieldPath path) {
      return properties.requiredBodyFields(path);
   }

   /** The violations of its properties; array items are not walked. */
   Stream<ConstraintViolation> violations(FieldPath field) {
      return properties.violations(field);
   }
}
