package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.stream.Stream;

/**
 * The members of a JSON body whose text holds {@code {{}, which Microcks would
 * read as a template of its own (E2.14), declared or not, at any depth of its
 * objects; a member of an array is not walked. Traffic is untrusted: a body
 * Foundry cannot read as an object holds none, and the walk stops at
 * {@value #DEEPEST} levels.
 */
final class TemplateMembers {
   static final int DEEPEST = 32;
   private static final String TEMPLATE = "{{";

   private TemplateMembers() {
   }

   /**
    * The paths, under that one, of the members of this body that hold a template.
    */
   static Stream<ValuePath> of(ExampleValue body, ValuePath under) {
      return walked(body.json(), under, 0);
   }

   private static Stream<ValuePath> walked(String json, ValuePath under, int depth) {
      if (depth >= DEEPEST) {
         return Stream.empty();
      }
      return readable(json).stream().flatMap(members -> templates(members, under, depth));
   }

   private static Stream<ValuePath> templates(JsonMembers members, ValuePath under, int depth) {
      return members.names().stream().flatMap(quoted -> {
         String name = new ExampleValue(quoted).text();
         ValuePath path = under.property(name);
         String value = members.member(name).orElse("");
         if (value.startsWith("{")) {
            return walked(value, path, depth + 1);
         }
         ExampleValue member = new ExampleValue(value);
         return member.isText() && member.text().contains(TEMPLATE) ? Stream.of(path) : Stream.empty();
      });
   }

   private static Optional<JsonMembers> readable(String json) {
      try {
         return Optional.of(JsonMembers.of(json));
      } catch (IndexOutOfBoundsException malformed) {
         return Optional.empty();
      }
   }
}
