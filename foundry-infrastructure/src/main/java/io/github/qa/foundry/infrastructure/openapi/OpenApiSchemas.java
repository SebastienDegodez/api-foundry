package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JsonProcessingException;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.swagger.v3.core.util.Json;
import io.swagger.v3.oas.models.media.Content;
import io.swagger.v3.oas.models.media.MediaType;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.oas.models.parameters.Parameter;
import io.swagger.v3.oas.models.parameters.RequestBody;
import io.swagger.v3.oas.models.responses.ApiResponse;
import io.swagger.v3.oas.models.responses.ApiResponses;
import java.io.UncheckedIOException;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Translates swagger-parser's parameters, request bodies, responses and schemas
 * into the design's value objects; every example value becomes JSON text.
 */
final class OpenApiSchemas {
   private static final String DECLARED_EXAMPLE = "example";

   private OpenApiSchemas() {
   }

   static Map<String, SchemaSpec> parameters(List<Parameter> pathParameters, List<Parameter> operationParameters) {
      Map<String, SchemaSpec> parameters = new LinkedHashMap<>();
      Stream.of(pathParameters, operationParameters).filter(list -> list != null).flatMap(List::stream)
            .forEach(parameter -> parameters.put(parameter.getName(),
                  schema(parameter.getSchema(), declaredExample(parameter.getExample(), parameter.getExamples()))));
      return parameters;
   }

   static Optional<SchemaSpec> requestBody(RequestBody body) {
      return Optional.ofNullable(body).map(RequestBody::getContent).flatMap(OpenApiSchemas::firstMediaType)
            .map(media -> schema(media.getValue().getSchema(), mediaExample(media.getValue())));
   }

   static List<ResponseSpec> responses(ApiResponses responses) {
      return Optional.ofNullable(responses).map(Map::entrySet).stream().flatMap(entries -> entries.stream())
            .map(response -> response(response.getKey(), response.getValue())).toList();
   }

   private static ResponseSpec response(String status, ApiResponse response) {
      Optional<Map.Entry<String, MediaType>> media = firstMediaType(response.getContent());
      Map<String, String> examples = new LinkedHashMap<>();
      media.map(Map.Entry::getValue).ifPresent(content -> declaredExamples(content, examples));
      return new ResponseSpec(status, media.map(Map.Entry::getKey).orElse(null),
            media.map(content -> schema(content.getValue().getSchema(), null)).orElse(null), examples);
   }

   private static void declaredExamples(MediaType media, Map<String, String> examples) {
      Optional.ofNullable(media.getExample()).ifPresent(example -> examples.put(DECLARED_EXAMPLE, json(example)));
      Optional.ofNullable(media.getExamples())
            .ifPresent(named -> named.forEach((name, example) -> examples.put(name, json(example.getValue()))));
   }

   private static Optional<Map.Entry<String, MediaType>> firstMediaType(Content content) {
      return Optional.ofNullable(content).flatMap(media -> media.entrySet().stream().findFirst());
   }

   private static String mediaExample(MediaType media) {
      return declaredExample(media.getExample(), media.getExamples());
   }

   private static String declaredExample(Object example, Map<String, io.swagger.v3.oas.models.examples.Example> named) {
      return Optional.ofNullable(example)
            .or(() -> Optional.ofNullable(named).flatMap(examples -> examples.values().stream().findFirst())
                  .map(io.swagger.v3.oas.models.examples.Example::getValue))
            .map(OpenApiSchemas::json).orElse(null);
   }

   private static SchemaSpec schema(Schema<?> schema, String declaredExample) {
      if (schema == null) {
         return null;
      }
      String example = Optional.ofNullable(declaredExample)
            .orElseGet(() -> Optional.ofNullable(schema.getExample()).map(OpenApiSchemas::json).orElse(null));
      List<String> enumeration = Optional.ofNullable(schema.getEnum()).stream().flatMap(List::stream)
            .map(OpenApiSchemas::json).toList();
      Map<String, SchemaSpec> properties = new LinkedHashMap<>();
      Optional.ofNullable(schema.getProperties())
            .ifPresent(declared -> declared.forEach((name, property) -> properties.put(name, schema(property, null))));
      return new SchemaSpec(schema.getType(), schema.getFormat(), enumeration, example, properties,
            Optional.ofNullable(schema.getRequired()).orElse(List.of()), schema(schema.getItems(), null));
   }

   private static String json(Object value) {
      try {
         return Json.mapper().writeValueAsString(value);
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
