package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.networknt.schema.Error;
import com.networknt.schema.InputFormat;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import com.networknt.schema.path.NodePath;
import io.swagger.v3.core.util.Json;
import io.swagger.v3.core.util.Json31;
import io.swagger.v3.oas.models.media.Schema;
import java.io.UncheckedIOException;
import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * A schema of the contract as JSON Schema, and what it refuses in a value
 * (E5.5): an OpenAPI 3.0 schema in draft 4, its dialect ({@code nullable} read
 * as a {@code null} type more), an OpenAPI 3.1 schema in draft 2020-12. Only
 * the annotations of a schema are taken off, never the values of {@code enum},
 * {@code const} or {@code default}; a {@code oneOf} no alternative matches is
 * explained by its closest one ({@link SchemaErrors}).
 */
final class SchemaViolations {
   private static final SchemaRegistry DRAFT_4 = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_4);
   private static final SchemaRegistry DRAFT_2020_12 = SchemaRegistry
         .withDefaultDialect(SpecificationVersion.DRAFT_2020_12);
   private static final ObjectMapper JSON = new ObjectMapper();
   private static final Set<String> ANNOTATIONS = Set.of("example", "examples", "description", "title", "xml",
         "externalDocs", "discriminator", "readOnly", "writeOnly", "deprecated", "nullable", "exampleSetFlag",
         "$schema");
   private static final Set<String> SCHEMA_MAPS = Set.of("properties", "patternProperties", "definitions", "$defs",
         "dependentSchemas");
   private static final Set<String> SCHEMA_LISTS = Set.of("allOf", "anyOf", "oneOf", "prefixItems");
   private static final Set<String> SCHEMAS = Set.of("items", "additionalProperties", "not", "if", "then", "else",
         "contains", "propertyNames", "unevaluatedProperties", "unevaluatedItems", "additionalItems");

   private final JsonNode tree;
   private final boolean openApi31;

   SchemaViolations(Schema<?> schema, boolean openApi31) {
      this.openApi31 = openApi31;
      this.tree = schema((openApi31 ? Json31.mapper() : Json.mapper()).valueToTree(schema), openApi31);
   }

   /**
    * What the schema refuses in that value, each oneOf by its closest alternative.
    */
   List<Error> of(JsonNode value) {
      SchemaRegistry registry = openApi31 ? DRAFT_2020_12 : DRAFT_4;
      return new SchemaErrors(
            registry.getSchema(write(tree), InputFormat.JSON).validate(write(value), InputFormat.JSON)).explained();
   }

   /**
    * What the schema allows where an error points ({@code S, M, L} for an
    * {@code enum}, {@code number} for a {@code type}, {@code 0.01} for a
    * {@code minimum}): the keyword's value, its list joined.
    */
   String allowed(Error error) {
      NodePath fragment = error.getSchemaLocation().getFragment();
      String pointer = IntStream.range(0, fragment.getNameCount())
            .mapToObj(index -> "/" + String.valueOf(fragment.getElement(index)).replace("~", "~0").replace("/", "~1"))
            .collect(Collectors.joining());
      JsonNode allowed = tree.at(pointer);
      if (allowed.isArray()) {
         return String.join(", ", java.util.stream.StreamSupport.stream(allowed.spliterator(), false)
               .map(SchemaViolations::text).toList());
      }
      return text(allowed);
   }

   private static String text(JsonNode node) {
      if (node.isMissingNode() || node.isNull()) {
         return "";
      }
      if (node.isNumber()) {
         return node.decimalValue().stripTrailingZeros().toPlainString();
      }
      return node.isValueNode() ? node.asText() : node.toString();
   }

   /** Takes the annotations off a schema and off every schema it holds. */
   private static JsonNode schema(JsonNode node, boolean openApi31) {
      if (!(node instanceof ObjectNode object)) {
         return node;
      }
      boolean nullable = object.path("nullable").asBoolean(false);
      ANNOTATIONS.forEach(object::remove);
      object.properties().forEach(member -> member.setValue(held(member.getKey(), member.getValue(), openApi31)));
      if (nullable && !openApi31 && object.path("type").isTextual()) {
         String type = object.path("type").asText();
         object.putArray("type").add(type).add("null");
      }
      return object;
   }

   private static JsonNode held(String keyword, JsonNode value, boolean openApi31) {
      if (SCHEMA_MAPS.contains(keyword) && value instanceof ObjectNode map) {
         map.properties().forEach(member -> member.setValue(schema(member.getValue(), openApi31)));
      }
      if (SCHEMA_LISTS.contains(keyword) && value instanceof ArrayNode list) {
         IntStream.range(0, list.size()).forEach(index -> list.set(index, schema(list.get(index), openApi31)));
      }
      if (SCHEMAS.contains(keyword)) {
         return value instanceof ArrayNode list ? held("allOf", list, openApi31) : schema(value, openApi31);
      }
      return value;
   }

   private static String write(JsonNode node) {
      try {
         return JSON.writeValueAsString(node);
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
