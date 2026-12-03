package io.github.qa.foundry.infrastructure.yaml;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.json.JsonMapper;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLGenerator;
import io.github.qa.foundry.application.design.port.ApiExamplesWriter;
import io.github.qa.foundry.domain.design.Example;
import io.github.qa.foundry.domain.design.ExampleRequest;
import io.github.qa.foundry.domain.design.ExampleResponse;
import io.github.qa.foundry.domain.design.ExampleSet;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.io.UncheckedIOException;

/**
 * Writes examples as an APIExamples {@code v1alpha1} file of Microcks: block
 * style, operations keyed {@code VERB /path}, {@code response.status} as a
 * string, numbers with their exact decimals ({@code 0.00}), keys in a fixed
 * order, so the same examples give the same bytes.
 */
public final class YamlApiExamplesWriter implements ApiExamplesWriter {
   private static final ObjectMapper JSON = JsonMapper.builder()
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .nodeFactory(JsonNodeFactory.withExactBigDecimals(true)).build();
   private static final ObjectMapper YAML = new ObjectMapper(YAMLFactory.builder()
         .disable(YAMLGenerator.Feature.WRITE_DOC_START_MARKER).enable(YAMLGenerator.Feature.MINIMIZE_QUOTES)
         .enable(YAMLGenerator.Feature.ALWAYS_QUOTE_NUMBERS_AS_STRINGS).build());

   @Override
   public String write(ApiIdentity api, ExampleSet examples) {
      ObjectNode file = YAML.createObjectNode();
      file.put("apiVersion", "mocks.microcks.io/v1alpha1");
      file.put("kind", "APIExamples");
      ObjectNode metadata = file.putObject("metadata");
      metadata.put("name", api.name().value());
      metadata.put("version", api.version().value());
      ObjectNode operations = file.putObject("operations");
      examples.stream().forEach(example -> operation(operations, example).set(example.name(), example(example)));
      try {
         return YAML.writeValueAsString(file);
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }

   private static ObjectNode operation(ObjectNode operations, Example example) {
      String key = example.operation().value();
      return operations.has(key) ? (ObjectNode) operations.get(key) : operations.putObject(key);
   }

   private static ObjectNode example(Example example) {
      ObjectNode node = JSON.createObjectNode();
      node.set("request", request(example.request()));
      node.set("response", response(example.response()));
      return node;
   }

   private static ObjectNode request(ExampleRequest request) {
      ObjectNode node = JSON.createObjectNode();
      if (!request.parameters().isEmpty()) {
         ObjectNode parameters = node.putObject("parameters");
         request.parameters().forEach((name, value) -> parameters.set(name, tree(value)));
      }
      request.body().ifPresent(body -> node.set("body", tree(body)));
      return node;
   }

   private static ObjectNode response(ExampleResponse response) {
      ObjectNode node = JSON.createObjectNode();
      node.put("status", response.status());
      response.payload().ifPresent(payload -> {
         node.put("mediaType", payload.mediaType().value());
         payload.body().ifPresent(body -> node.set("body", tree(body)));
      });
      return node;
   }

   /**
    * The value as JSON; a body observed in traffic that its media type calls JSON
    * but is not, as the text it was (E2.3).
    */
   private static JsonNode tree(ExampleValue value) {
      try {
         return JSON.readTree(value.json());
      } catch (JsonProcessingException notJson) {
         return JSON.getNodeFactory().textNode(value.json());
      }
   }
}
