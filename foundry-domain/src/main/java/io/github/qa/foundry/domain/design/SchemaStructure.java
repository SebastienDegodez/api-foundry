package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The shape of a schema: its type and its members. */
public record SchemaStructure(SchemaType type, SchemaMembers members) {
   Optional<ExampleValue> nominalValue() {
      if (type.isObject()) {
         return Optional.of(members.nominalObject());
      }
      if (type.isArray()) {
         return Optional.of(members.nominalArray());
      }
      return Optional.empty();
   }
}
