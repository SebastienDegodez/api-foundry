package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.databind.node.TextNode;
import com.networknt.schema.Error;
import com.networknt.schema.InputFormat;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import io.swagger.v3.core.util.Json;
import io.swagger.v3.oas.models.media.Schema;
import java.io.UncheckedIOException;
import java.math.BigDecimal;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * One value against the schema of the contract at its path (E5.5), checked by
 * networknt json-schema-validator with draft 4, the dialect of OpenAPI 3.0
 * ({@code nullable} read as a {@code null} type more). A broken constraint of
 * the value itself is named with what the schema allows ({@code OutOfEnum},
 * {@code S, M, L}); any other, deeper in an object or a list, is
 * {@code OutOfContract} with the validator's message.
 */
record SchemaViolations(Schema<?> schema) {
   private static final SchemaRegistry DRAFT_4 = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_4);
   private static final ObjectMapper JSON = new ObjectMapper()
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS, DeserializationFeature.FAIL_ON_TRAILING_TOKENS)
         .setNodeFactory(JsonNodeFactory.withExactBigDecimals(true));
   private static final Set<String> ANNOTATIONS = Set.of("example", "examples", "description", "title", "xml",
         "externalDocs", "discriminator", "readOnly", "writeOnly", "deprecated", "nullable", "exampleSetFlag");

   private static final Map<String, Rule> RULES = Map.of("enum",
         new Rule(ConformanceReason.OUT_OF_ENUM, schema -> listed(schema.getEnum())), "type",
         new Rule(ConformanceReason.WRONG_TYPE, schema -> text(schema.getType())), "minimum",
         new Rule(ConformanceReason.BELOW_MINIMUM, schema -> plain(schema.getMinimum())), "maximum",
         new Rule(ConformanceReason.ABOVE_MAXIMUM, schema -> plain(schema.getMaximum())), "minLength",
         new Rule(ConformanceReason.TOO_SHORT, schema -> text(schema.getMinLength())), "maxLength",
         new Rule(ConformanceReason.TOO_LONG, schema -> text(schema.getMaxLength())), "pattern",
         new Rule(ConformanceReason.PATTERN_MISMATCH, schema -> text(schema.getPattern())), "format",
         new Rule(ConformanceReason.FORMAT_MISMATCH, schema -> text(schema.getFormat())));

   /** What the schema refuses in that value, typed as JSON or as text. */
   ConformanceFindings of(String value) {
      List<Error> errors = DRAFT_4.getSchema(jsonSchema(), InputFormat.JSON).validate(json(value), InputFormat.JSON);
      return new ConformanceFindings(errors.stream().map(this::finding).distinct().toList());
   }

   private ConformanceFinding finding(Error error) {
      Rule rule = RULES.get(error.getKeyword());
      if (rule == null || error.getInstanceLocation().getNameCount() > 0) {
         return new ConformanceFinding(ConformanceReason.OUT_OF_CONTRACT, error.getMessage());
      }
      return new ConformanceFinding(rule.reason(), rule.detail().apply(schema));
   }

   /**
    * The schema as JSON Schema: annotations off, {@code nullable} as a type more.
    */
   private String jsonSchema() {
      return write(strip(Json.mapper().valueToTree(schema)));
   }

   private static JsonNode strip(JsonNode node) {
      if (node instanceof ObjectNode object) {
         boolean nullable = object.path("nullable").asBoolean(false);
         ANNOTATIONS.forEach(object::remove);
         object.properties().forEach(member -> member.setValue(strip(member.getValue())));
         nullableType(object, nullable);
      }
      if (node instanceof ArrayNode array) {
         array.forEach(SchemaViolations::strip);
      }
      return node;
   }

   private static void nullableType(ObjectNode object, boolean nullable) {
      if (nullable && object.path("type").isTextual()) {
         String type = object.path("type").asText();
         object.putArray("type").add(type).add("null");
      }
   }

   /**
    * The value as JSON ({@code 0.10}, {@code "XL"}); a text when it is not wholly
    * JSON.
    */
   private static String json(String value) {
      try {
         return write(JSON.readTree(value));
      } catch (JsonProcessingException notJson) {
         return write(TextNode.valueOf(value));
      }
   }

   private static String write(JsonNode node) {
      try {
         return JSON.writeValueAsString(node);
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }

   private static String listed(List<?> values) {
      return Optional.ofNullable(values).orElse(List.of()).stream().map(String::valueOf)
            .collect(Collectors.joining(", "));
   }

   private static String plain(BigDecimal bound) {
      return Optional.ofNullable(bound).map(BigDecimal::toPlainString).orElse("");
   }

   private static String text(Object value) {
      return Optional.ofNullable(value).map(String::valueOf).orElse("");
   }

   private record Rule(ConformanceReason reason, Function<Schema<?>, String> detail) {
   }
}
