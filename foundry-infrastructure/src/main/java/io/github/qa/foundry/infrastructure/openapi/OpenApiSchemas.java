package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JsonProcessingException;
import io.github.qa.foundry.domain.design.BodySpec;
import io.github.qa.foundry.domain.design.DeclaredContent;
import io.github.qa.foundry.domain.design.DeclaredType;
import io.github.qa.foundry.domain.design.DeclaredExamples;
import io.github.qa.foundry.domain.design.DeclaredHeaders;
import io.github.qa.foundry.domain.design.DeclaredValues;
import io.github.qa.foundry.domain.design.EnumeratedValues;
import io.github.qa.foundry.domain.design.ExampleValue;
import io.github.qa.foundry.domain.design.LengthRange;
import io.github.qa.foundry.domain.design.NumericBound;
import io.github.qa.foundry.domain.design.NumericRange;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.Properties;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.SchemaConstraints;
import io.github.qa.foundry.domain.design.SchemaMembers;
import io.github.qa.foundry.domain.design.SchemaSpec;
import io.github.qa.foundry.domain.design.SchemaStructure;
import io.github.qa.foundry.domain.design.SchemaType;
import io.swagger.v3.core.util.Json;
import io.swagger.v3.oas.models.media.Content;
import io.swagger.v3.oas.models.media.MediaType;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.oas.models.parameters.Parameter;
import io.swagger.v3.oas.models.parameters.RequestBody;
import io.swagger.v3.oas.models.responses.ApiResponse;
import io.swagger.v3.oas.models.responses.ApiResponses;
import java.io.UncheckedIOException;
import java.math.BigDecimal;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.Set;
import java.util.stream.Stream;

/**
 * Translates swagger-parser's parameters, request bodies, responses and schemas
 * into the design's value objects; every example value becomes JSON text.
 */
final class OpenApiSchemas {
   private static final String DECLARED_EXAMPLE = "example";

   private static final String PATH = "path";
   private static final String QUERY = "query";
   private static final Set<String> EXAMPLE_PLACES = Set.of(PATH, QUERY);

   private OpenApiSchemas() {
   }

   static RequestSpec request(List<Parameter> pathParameters, List<Parameter> operationParameters, RequestBody body) {
      return new RequestSpec(parameters(pathParameters, operationParameters), requestBody(body));
   }

   /**
    * The path and query parameters an example gives values to, by name, as
    * Microcks reads them: an operation's parameter replaces its path item's of the
    * same name and place, a header or a cookie is no example parameter, and a
    * query parameter named as a path parameter gives way to it.
    */
   private static ParameterSpecs parameters(List<Parameter> pathParameters, List<Parameter> operationParameters) {
      SequencedMap<String, Parameter> byPlace = new LinkedHashMap<>();
      Stream.of(pathParameters, operationParameters).filter(list -> list != null).flatMap(List::stream)
            .filter(parameter -> parameter.getName() != null && EXAMPLE_PLACES.contains(place(parameter)))
            .forEach(parameter -> byPlace.put(place(parameter) + " " + parameter.getName(), parameter));
      SequencedMap<String, SchemaSpec> parameters = new LinkedHashMap<>();
      Stream.of(PATH, QUERY)
            .forEach(place -> byPlace.values().stream()
                  .filter(parameter -> place.equals(place(parameter)) && !parameters.containsKey(parameter.getName()))
                  .forEach(parameter -> schema(parameter.getSchema(),
                        declaredExample(parameter.getExample(), parameter.getExamples()))
                        .ifPresent(schema -> parameters.put(parameter.getName(), schema))));
      return new ParameterSpecs(parameters);
   }

   /** Where a parameter sits; a parameter that says nothing is read as a query. */
   private static String place(Parameter parameter) {
      return Optional.ofNullable(parameter.getIn()).orElse(QUERY);
   }

   private static Optional<SchemaSpec> requestBody(RequestBody body) {
      return Optional.ofNullable(body).map(RequestBody::getContent).flatMap(OpenApiSchemas::firstMediaType)
            .flatMap(media -> schema(media.getValue().getSchema(), mediaExample(media.getValue())));
   }

   /**
    * The responses an operation declares, in contract order, and the names of the
    * headers each status declares (E2.9).
    */
   static ResponseSpecs responses(ApiResponses responses) {
      Map<String, ApiResponse> declared = Optional.<Map<String, ApiResponse>>ofNullable(responses).orElse(Map.of());
      Map<String, List<String>> headers = new LinkedHashMap<>();
      declared.forEach((status, response) -> headers.put(status,
            Optional.ofNullable(response.getHeaders()).map(Map::keySet).map(List::copyOf).orElse(List.of())));
      return new ResponseSpecs(
            declared.entrySet().stream().map(response -> response(response.getKey(), response.getValue())).toList(),
            new DeclaredHeaders(headers));
   }

   private static ResponseSpec response(String status, ApiResponse response) {
      return new ResponseSpec(status, firstMediaType(response.getContent()).map(OpenApiSchemas::content),
            Optional.ofNullable(response.getContent()).map(Map::keySet).stream().flatMap(Set::stream)
                  .map(io.github.qa.foundry.domain.design.MediaType::new).toList());
   }

   private static DeclaredContent content(Map.Entry<String, MediaType> media) {
      MediaType content = media.getValue();
      return new DeclaredContent(new io.github.qa.foundry.domain.design.MediaType(media.getKey()),
            new BodySpec(schema(content.getSchema(), Optional.empty()), declaredExamples(content)));
   }

   private static DeclaredExamples declaredExamples(MediaType media) {
      SequencedMap<String, ExampleValue> examples = new LinkedHashMap<>();
      Optional.ofNullable(media.getExample()).ifPresent(example -> examples.put(DECLARED_EXAMPLE, json(example)));
      Optional.ofNullable(media.getExamples())
            .ifPresent(named -> named.forEach((name, example) -> examples.put(name, json(example.getValue()))));
      return new DeclaredExamples(examples);
   }

   private static Optional<Map.Entry<String, MediaType>> firstMediaType(Content content) {
      return Optional.ofNullable(content).flatMap(media -> media.entrySet().stream().findFirst());
   }

   private static Optional<ExampleValue> mediaExample(MediaType media) {
      return declaredExample(media.getExample(), media.getExamples());
   }

   private static Optional<ExampleValue> declaredExample(Object example,
         Map<String, io.swagger.v3.oas.models.examples.Example> named) {
      return Optional.ofNullable(example)
            .or(() -> Optional.ofNullable(named).flatMap(examples -> examples.values().stream().findFirst())
                  .map(io.swagger.v3.oas.models.examples.Example::getValue))
            .map(OpenApiSchemas::json);
   }

   private static Optional<SchemaSpec> schema(Schema<?> schema, Optional<ExampleValue> declaredExample) {
      return Optional.ofNullable(schema)
            .map(declared -> new SchemaSpec(declaredValues(declared, declaredExample),
                  new SchemaStructure(new SchemaType(declaredType(declared), declared.getFormat()), members(declared)),
                  constraints(declared)));
   }

   /**
    * Its type, and whether it admits {@code null}: {@code nullable: true} (OpenAPI
    * 3.0) or {@code "null"} among its types (3.1), whose other type names it.
    */
   private static DeclaredType declaredType(Schema<?> schema) {
      Set<String> types = Optional.ofNullable(schema.getTypes()).orElse(Set.of());
      String name = Optional.ofNullable(schema.getType())
            .orElseGet(() -> types.stream().filter(type -> !"null".equals(type)).findFirst().orElse(null));
      return new DeclaredType(name, Boolean.TRUE.equals(schema.getNullable()) || types.contains("null"));
   }

   /**
    * Minimum, maximum (OpenAPI 3.0 exclusive flags, 3.1 exclusive values),
    * {@code multipleOf}, minLength, maxLength and pattern.
    */
   private static SchemaConstraints constraints(Schema<?> schema) {
      return new SchemaConstraints(
            new NumericRange(
                  bound(schema.getMinimum(), schema.getExclusiveMinimum(), schema.getExclusiveMinimumValue()),
                  bound(schema.getMaximum(), schema.getExclusiveMaximum(), schema.getExclusiveMaximumValue()),
                  Optional.ofNullable(schema.getMultipleOf())),
            new LengthRange(Optional.ofNullable(schema.getMinLength()), Optional.ofNullable(schema.getMaxLength())),
            Optional.ofNullable(schema.getPattern()));
   }

   private static Optional<NumericBound> bound(BigDecimal value, Boolean exclusive, BigDecimal exclusiveValue) {
      return Optional.ofNullable(exclusiveValue).map(bound -> new NumericBound(bound, true))
            .or(() -> Optional.ofNullable(value).map(bound -> new NumericBound(bound, Boolean.TRUE.equals(exclusive))));
   }

   private static DeclaredValues declaredValues(Schema<?> schema, Optional<ExampleValue> declaredExample) {
      Optional<ExampleValue> example = declaredExample
            .or(() -> Optional.ofNullable(schema.getExample()).map(OpenApiSchemas::json));
      return new DeclaredValues(example, new EnumeratedValues(
            Optional.ofNullable(schema.getEnum()).stream().flatMap(List::stream).map(OpenApiSchemas::json).toList()));
   }

   private static SchemaMembers members(Schema<?> schema) {
      SequencedMap<String, SchemaSpec> properties = new LinkedHashMap<>();
      Optional.ofNullable(schema.getProperties()).ifPresent(declared -> declared.forEach(
            (name, property) -> schema(property, Optional.empty()).ifPresent(spec -> properties.put(name, spec))));
      return new SchemaMembers(new Properties(properties, Optional.ofNullable(schema.getRequired()).orElse(List.of())),
            schema(schema.getItems(), Optional.empty()));
   }

   private static ExampleValue json(Object value) {
      try {
         return new ExampleValue(Json.mapper().writeValueAsString(value));
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
