package io.github.qa.foundry.infrastructure.checks;

import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.Operation;
import io.swagger.v3.oas.models.PathItem;
import io.swagger.v3.oas.models.media.Content;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.oas.models.parameters.Parameter;
import io.swagger.v3.oas.models.responses.ApiResponse;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The schema the contract gives the root of an edited value (E5.5), in the
 * item's operation: its request body, the response of the example's status
 * (that status, else its range {@code 4XX}, else {@code default}; the first
 * success when the example tells no status), or one parameter; and whether that
 * root is required. The edited value is checked inside this root, so that
 * {@code oneOf}, {@code anyOf} and {@code allOf} hold it as they hold the whole
 * example.
 */
record ValueSchema(Schema<?> schema, boolean required) {
   private static final String JSON = "application/json";
   private static final String DEFAULT = "default";

   /** The schema of the place's root, if the contract gives one. */
   static Optional<ValueSchema> root(OpenAPI api, String operation, ValuePlace place, Optional<String> status) {
      return operation(api, operation).flatMap(found -> switch (place.kind()) {
         case "request.body" -> Optional.ofNullable(found.getRequestBody())
               .flatMap(body -> body(body.getContent(), Boolean.TRUE.equals(body.getRequired())));
         case "response.body" -> response(found, status).flatMap(response -> body(response.getContent(), true));
         case "request.parameters" -> Stream.ofNullable(found.getParameters()).flatMap(List::stream)
               .filter(parameter -> place.parameter().equals(parameter.getName())).findFirst()
               .flatMap(ValueSchema::parameter);
         default -> Optional.empty();
      });
   }

   private static Optional<ValueSchema> parameter(Parameter parameter) {
      return Optional.ofNullable(parameter.getSchema())
            .map(schema -> new ValueSchema(schema, Boolean.TRUE.equals(parameter.getRequired())));
   }

   private static Optional<ValueSchema> body(Content content, boolean required) {
      return Optional.ofNullable(content)
            .flatMap(media -> Stream.concat(Stream.ofNullable(media.get(JSON)), media.values().stream())
                  .filter(type -> type.getSchema() != null).findFirst())
            .map(type -> new ValueSchema(type.getSchema(), required));
   }

   /**
    * The response of that status, of its range, or the default one; without
    * status, the first success, else the first response.
    */
   static Optional<ApiResponse> response(Operation operation, Optional<String> status) {
      Map<String, ApiResponse> responses = Optional.<Map<String, ApiResponse>>ofNullable(operation.getResponses())
            .orElse(Map.of());
      Optional<String> given = status.map(String::strip).filter(code -> !code.isEmpty());
      if (given.isPresent()) {
         String code = given.get();
         return Stream.of(code, code.charAt(0) + "XX", code.charAt(0) + "xx", DEFAULT).map(responses::get)
               .filter(found -> found != null).findFirst();
      }
      return responses.entrySet().stream().filter(entry -> entry.getKey().startsWith("2")).map(Map.Entry::getValue)
            .findFirst().or(() -> responses.values().stream().findFirst());
   }

   /**
    * The operation {@code VERB /path}, the parameters of its path added to its
    * own.
    */
   private static Optional<Operation> operation(OpenAPI api, String key) {
      int space = key.indexOf(' ');
      if (space < 0 || api.getPaths() == null) {
         return Optional.empty();
      }
      PathItem item = api.getPaths().get(key.substring(space + 1));
      if (item == null) {
         return Optional.empty();
      }
      String verb = key.substring(0, space).toUpperCase(Locale.ROOT);
      return item.readOperationsMap().entrySet().stream().filter(entry -> entry.getKey().name().equals(verb))
            .map(Map.Entry::getValue).findFirst().map(found -> withPathParameters(found, item));
   }

   private static Operation withPathParameters(Operation operation, PathItem item) {
      List<Parameter> parameters = Stream.concat(Stream.ofNullable(operation.getParameters()).flatMap(List::stream),
            Stream.ofNullable(item.getParameters()).flatMap(List::stream)).toList();
      return new Operation().parameters(parameters).requestBody(operation.getRequestBody())
            .responses(operation.getResponses());
   }
}
