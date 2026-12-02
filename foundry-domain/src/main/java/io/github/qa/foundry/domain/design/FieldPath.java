package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * Where a field sits in a request: a parameter's name, or the names of the body
 * properties down to it, written {@code customer.email}.
 */
public record FieldPath(List<String> names) {
   public FieldPath {
      names = List.copyOf(names);
   }

   static FieldPath root() {
      return new FieldPath(List.of());
   }

   static FieldPath of(String name) {
      return new FieldPath(List.of(name));
   }

   FieldPath child(String name) {
      return new FieldPath(Stream.concat(names.stream(), Stream.of(name)).toList());
   }

   String head() {
      return names.getFirst();
   }

   FieldPath tail() {
      return new FieldPath(names.subList(1, names.size()));
   }

   boolean isLast() {
      return names.size() == 1;
   }

   public String text() {
      return String.join(".", names);
   }
}
