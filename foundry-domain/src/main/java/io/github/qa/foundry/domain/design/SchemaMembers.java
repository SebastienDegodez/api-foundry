package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * The members of a schema: the properties of an object, the items of an array.
 */
public record SchemaMembers(Properties properties, Optional<SchemaSpec> items) {
   public static SchemaMembers none() {
      return new SchemaMembers(Properties.none(), Optional.empty());
   }

   ExampleValue nominalObject() {
      return properties.nominalObject();
   }

   ExampleValue objectWith(FieldPath path, ExampleValue value) {
      return properties.objectWith(path, value);
   }

   List<RequestField> bodyFields(FieldPath path) {
      return properties.bodyFields(path);
   }

   /** An array of the item's value; an empty array when the item has none. */
   ExampleValue nominalArray() {
      return new ExampleValue("[" + items.flatMap(SchemaSpec::nominalValue).map(ExampleValue::json).orElse("") + "]");
   }
}
