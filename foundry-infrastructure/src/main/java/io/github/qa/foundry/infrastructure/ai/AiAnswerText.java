package io.github.qa.foundry.infrastructure.ai;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.core.StreamReadConstraints;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.json.JsonMapper;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;

/**
 * The text an AI engine answered, untrusted (E4.5): its first JSON object, from
 * its first {@code {} to its last {@code }}, and in it one value per gap by its
 * number, a JSON number, string or boolean, or an object {@code {"value": …,
 * "skill": "<name>"}} naming the skill that shaped it (E4.1), a name of at most
 * {@value #LONGEST_SKILL} characters. JSON is read with bounded nesting
 * ({@value #DEEPEST}) and number lengths ({@value #LONGEST_NUMBER}); a number
 * whose scale or precision goes beyond {@value #LONGEST_NUMBER} is no value:
 * {@code 1e999999999} would otherwise be written as a billion digits.
 */
final class AiAnswerText {
   static final int LONGEST_NUMBER = 512;
   static final int DEEPEST = 32;
   static final int LONGEST_SKILL = 64;
   private static final String VALUE = "value";
   private static final String SKILL = "skill";
   static final ObjectMapper JSON = JsonMapper
         .builder(com.fasterxml.jackson.core.JsonFactory.builder()
               .streamReadConstraints(
                     StreamReadConstraints.builder().maxNestingDepth(DEEPEST).maxNumberLength(LONGEST_NUMBER).build())
               .build())
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .nodeFactory(JsonNodeFactory.withExactBigDecimals(true)).build();

   private AiAnswerText() {
   }

   /** The first JSON object of the text; none when it holds none. */
   static Optional<JsonNode> jsonObject(String text) {
      int start = text.indexOf('{');
      int end = text.lastIndexOf('}');
      if (start < 0 || end < start) {
         return Optional.empty();
      }
      try {
         return Optional.of(JSON.readTree(text.substring(start, end + 1))).filter(JsonNode::isObject);
      } catch (JsonProcessingException | RuntimeException notJson) {
         return Optional.empty();
      }
   }

   /** One answer per gap, by its number: a number, a string or a boolean. */
   static List<Optional<String>> values(JsonNode answer, int gaps) {
      return IntStream.rangeClosed(1, gaps).mapToObj(number -> answer.path(String.valueOf(number)))
            .map(AiAnswerText::proposed).map(AiAnswerText::scalar).toList();
   }

   /** One skill name per gap, by its number, when its answer names one. */
   static List<Optional<String>> skills(JsonNode answer, int gaps) {
      return IntStream.rangeClosed(1, gaps).mapToObj(number -> answer.path(String.valueOf(number)))
            .map(value -> value.path(SKILL)).map(AiAnswerText::skillName).toList();
   }

   /** The value itself, or the value an object holds under {@code value}. */
   private static JsonNode proposed(JsonNode answer) {
      if (answer.isObject()) {
         return answer.path(VALUE);
      }
      return answer;
   }

   private static Optional<String> skillName(JsonNode name) {
      return Optional.of(name).filter(JsonNode::isTextual).map(JsonNode::asText)
            .filter(text -> text.length() <= LONGEST_SKILL);
   }

   private static Optional<String> scalar(JsonNode value) {
      if (!value.isNumber() && !value.isTextual() && !value.isBoolean()) {
         return Optional.empty();
      }
      if (value.isBigDecimal()) {
         return plain(value.decimalValue());
      }
      try {
         return Optional.of(JSON.writeValueAsString(value));
      } catch (JsonProcessingException unwritable) {
         return Optional.empty();
      }
   }

   private static Optional<String> plain(BigDecimal number) {
      return Optional.of(number).filter(
            bounded -> Math.abs((long) bounded.scale()) <= LONGEST_NUMBER && bounded.precision() <= LONGEST_NUMBER)
            .map(BigDecimal::toPlainString);
   }
}
