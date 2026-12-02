package io.github.qa.foundry.domain.design;

import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * A value of an example, written as JSON text: a body, a parameter or a part of
 * either.
 */
public record ExampleValue(String json) {
   static final ExampleValue EMPTY_OBJECT = new ExampleValue("{}");
   private static final Pattern TEXT = Pattern.compile("\"(.*)\"", Pattern.DOTALL);
   private static final Pattern NUMBER = Pattern.compile("-?\\d+(\\.\\d+)?([eE][+-]?\\d+)?");

   /** A JSON string holding that text. */
   static ExampleValue ofText(String text) {
      return new ExampleValue(JsonMembers.quoted(text));
   }

   boolean isNumber() {
      return NUMBER.matcher(json).matches();
   }

   boolean isText() {
      return TEXT.matcher(json).matches();
   }

   /** The text of a JSON string, as written between its quotes; else the JSON. */
   String text() {
      Matcher text = TEXT.matcher(json);
      return text.matches() ? text.group(1) : json;
   }

   /**
    * This object with the field at {@code path} set to {@code value}, or removed
    * when there is none; a missing object on the way is created, a value that is
    * not an object on the way is replaced by one.
    */
   ExampleValue replaced(FieldPath path, Optional<ExampleValue> value) {
      JsonMembers members = JsonMembers.of(json);
      String name = path.head();
      FieldPath rest = path.tail();
      if (rest.isRoot()) {
         return new ExampleValue(
               value.map(member -> members.with(name, member.json())).orElseGet(() -> members.without(name)));
      }
      ExampleValue child = members.member(name).map(ExampleValue::new).orElse(EMPTY_OBJECT);
      return new ExampleValue(members.with(name, child.replaced(rest, value).json()));
   }
}
