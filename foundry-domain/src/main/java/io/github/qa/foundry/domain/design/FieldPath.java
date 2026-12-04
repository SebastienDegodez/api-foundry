package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * Where a field sits in a request: a parameter's name, or the names of the body
 * properties from its root down to it, written {@code customer.email}; empty
 * for the body itself.
 */
public record FieldPath(List<String> names) {
   public FieldPath {
      names = List.copyOf(names);
   }

   public static FieldPath root() {
      return new FieldPath(List.of());
   }

   static FieldPath of(String name) {
      return new FieldPath(List.of(name));
   }

   FieldPath child(String name) {
      return new FieldPath(Stream.concat(names.stream(), Stream.of(name)).toList());
   }

   boolean isRoot() {
      return names.isEmpty();
   }

   /** The name of the field itself: {@code email} in {@code customer.email}. */
   String last() {
      return names.getLast();
   }

   String head() {
      return names.getFirst();
   }

   FieldPath tail() {
      return new FieldPath(names.subList(1, names.size()));
   }

   /** Where the field sits in an example's request body. */
   ValuePath inRequestBody() {
      return under(ValuePath.requestBody());
   }

   /** Where the field sits in an example's response body. */
   ValuePath inResponseBody() {
      return under(ValuePath.responseBody());
   }

   private ValuePath under(ValuePath body) {
      ValuePath path = body;
      for (String name : names) {
         path = path.property(name);
      }
      return path;
   }

   /** The path written with {@code .} between names. */
   public String text() {
      return String.join(".", names);
   }
}
