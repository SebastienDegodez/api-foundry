package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * The members of a schema: the properties of an object, the items of an array.
 */
public record SchemaMembers(Properties properties, Optional<SchemaSpec> items) {
   public static SchemaMembers none() {
      return new SchemaMembers(Properties.none(), Optional.empty());
   }
}
