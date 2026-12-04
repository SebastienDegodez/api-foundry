package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * The scalars of one observed JSON body and their field (E4.7), read without
 * library: a string as its text, a number or a boolean as written, {@code null}
 * none; the field the member names from the root joined by {@code .}, array
 * indexes dropped. Traffic is untrusted (§11 Données): a body over
 * {@value BodyReader#LONGEST} characters is not read, nor values nested deeper
 * than {@value #DEEPEST} levels, nor scalars beyond the first {@value #MOST}; a
 * body Foundry cannot read gives none, every failure caught.
 */
final class BodyScalars {
   static final int DEEPEST = 16;
   static final int MOST = 1_000;
   private static final Pattern LITERAL = Pattern.compile("true|false|-?\\d+(?:\\.\\d+)?(?:[eE][+-]?\\d+)?");

   private BodyScalars() {
   }

   /** The values of this body, in body order. */
   static List<TrafficValue> of(String body) {
      if (body.length() > BodyReader.LONGEST) {
         return List.of();
      }
      try {
         return scalars("", new ExampleValue(body.strip()), 0).limit(MOST).flatMap(Optional::stream).toList();
      } catch (RuntimeException unreadable) {
         return List.of();
      }
   }

   private static Stream<Optional<TrafficValue>> scalars(String field, ExampleValue value, int depth) {
      if (depth > DEEPEST) {
         return Stream.empty();
      }
      Optional<SequencedMap<String, ExampleValue>> members = JsonText.members(value);
      if (members.isPresent()) {
         return members.get().entrySet().stream()
               .flatMap(member -> scalars(joined(field, member.getKey()), member.getValue(), depth + 1));
      }
      return JsonText.elements(value).map(elements -> elements.stream())
            .map(elements -> elements.flatMap(element -> scalars(field, element, depth + 1)))
            .orElseGet(() -> Stream.of(text(value).flatMap(text -> TrafficValue.named(field, text))));
   }

   private static String joined(String field, String name) {
      return field.isEmpty() ? name : field + "." + name;
   }

   /**
    * A string's text, a number or a boolean as written; none for anything else.
    */
   private static Optional<String> text(ExampleValue value) {
      if (value.isText()) {
         return Optional.of(JsonStrings.unquoted(value.json()));
      }
      return Optional.of(value.json()).filter(json -> LITERAL.matcher(json).matches());
   }
}
