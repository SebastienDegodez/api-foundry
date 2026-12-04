package io.github.qa.foundry.domain.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.Collectors;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.CsvSource;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * Foundry's own strict, bounded JSON reader of observed bodies (§11 Données):
 * each value is written back as its shape, {@code {a:integer}}, so that a test
 * reads what was understood; an unreadable body is {@code unreadable}.
 */
class BodyReaderTest {
   @ParameterizedTest
   @CsvSource(delimiter = '|', value = {"0|integer", "-0|integer", "42|integer", "-17|integer", "1.5|number",
         "-0.25|number", "1e5|number", "1E+5|number", "2e-3|number", "1e99999999999|number", "true|boolean",
         "false|boolean", "null|null", "\"text\"|string", "\"***\"|masked", "\"REDACTED\"|masked", "\"XXX\"|string",
         "' \t\n\r 7 \r\n'|integer", "{}|{}", "[]|[]", "'{\"a\" : 1 , \"b\":[true,null]}'|{a:integer,b:[boolean,null]}",
         "'[ {\"a\":\"x\"} , 2 ]'|[{a:string},integer]"})
   void readsEachKindByItsCharacters(String body, String shape) {
      assertEquals(shape, shape(body));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", " ", "{", "}", "[", "[1,]", "{\"a\":1,}", "{\"a\" 1}", "{a:1}", "{1:2}", "{\"a\":}",
         "01", "1.", ".5", "-", "+1", "1e", "1e+", "--1", "0x10", "tru", "nul", "falsy", "\"open", "\"\\x\"",
         "\"\\u12G4\"", "\"\\u\u0661\u0662\u0663\u0664\"", "\"\\u12\"", "{} x", "[1] [2]", "\"a\tb\"", "\"\u0001\"",
         "NaN", "Infinity", "[1 2]", "{\"a\":1 \"b\":2}"})
   void anInvalidBodyIsUnreadable(String body) {
      assertEquals("unreadable", shape(body));
   }

   @Test
   void escapesAreDecodedInNames() {
      assertEquals("{ab:integer,\"/\\\b\f\n\r\t:integer}", shape("{\"a\\u0062\":1,\"\\\"\\/\\\\\\b\\f\\n\\r\\t\":2}"));
   }

   @Test
   void aLongStringIsNeverReadAsMasked() {
      assertEquals("string", shape("\"" + "*".repeat(MaskedText.LONGEST + 1) + "\""));
      assertEquals("masked", shape("\"" + "*".repeat(MaskedText.LONGEST) + "\""));
   }

   @Test
   void aRepeatedNameKeepsItsFirstValue() {
      assertEquals("{a:integer,b:string}", shape("{\"a\":1,\"b\":\"x\",\"a\":\"y\"}"));
   }

   @Test
   void aNameLongerThanTheLimitIsSkipped() {
      String kept = "k".repeat(BodyReader.LONGEST_NAME);
      String skipped = "s".repeat(BodyReader.LONGEST_NAME + 1);
      assertEquals("{" + kept + ":integer}", shape("{\"" + kept + "\":1,\"" + skipped + "\":2}"));
   }

   @Test
   void aBodyLongerThanTheLimitIsUnreadable() {
      String longest = "\"" + "a".repeat(BodyReader.LONGEST - 2) + "\"";
      assertEquals("string", shape(longest));
      assertEquals("unreadable", shape(longest + " "));
   }

   @Test
   void valuesNestedTooDeepGiveTheirKindTheirContentUnread() {
      String nested = "[".repeat(BodyReader.DEEPEST) + "{\"a\":\"]}\"}" + "]".repeat(BodyReader.DEEPEST);
      assertEquals("[".repeat(BodyReader.DEEPEST) + "{object}" + "]".repeat(BodyReader.DEEPEST), shape(nested));
      assertEquals("[".repeat(BodyReader.DEEPEST) + "array" + "]".repeat(BodyReader.DEEPEST),
            shape("[".repeat(200) + "]".repeat(200)));
   }

   @Test
   void anUnclosedDeepValueIsUnreadable() {
      assertEquals("unreadable", shape("[".repeat(200)));
      assertEquals("unreadable", shape("[".repeat(BodyReader.DEEPEST) + "[\"]" + "]".repeat(BodyReader.DEEPEST)));
   }

   /**
    * The shape of a body as read: kinds, objects {@code {name:shape}}, arrays
    * {@code [shape]}.
    */
   static String shape(String body) {
      return BodyReader.read(body).map(BodyReaderTest::shape).orElse("unreadable");
   }

   private static String shape(BodyValue value) {
      return switch (value) {
         case BodyObject object -> members(object);
         case BodyArray array ->
            array.elements().stream().map(BodyReaderTest::shape).collect(Collectors.joining(",", "[", "]"));
         case BodyScalar scalar -> Optional.of(scalar.kind()).filter(kind -> kind == ObservedKind.OBJECT)
               .map(kind -> "{object}").orElse(scalar.kind().type());
      };
   }

   private static String members(BodyObject object) {
      List<String> members = new ArrayList<>();
      object.members().forEach((name, value) -> members.add(name + ":" + shape(value)));
      return members.stream().collect(Collectors.joining(",", "{", "}"));
   }
}
