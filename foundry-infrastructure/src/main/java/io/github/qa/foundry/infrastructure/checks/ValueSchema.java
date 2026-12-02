package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.domain.proposal.ConformanceFindings;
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
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * The schema the contract gives a value of an example (E5.5), found by the
 * value's path in the item's operation: {@code request.body.<…>} in its request
 * body, {@code response.body.<…>} in the response of the example's status (the
 * first success, else the first response, when the example tells none),
 * {@code request.parameters.<name>} in that parameter; then member by member
 * ({@code customer.email}) and item by item ({@code [0]}). Whether its field is
 * required comes with it.
 */
record ValueSchema(Schema<?> schema, boolean required) {
   private static final Pattern SEGMENT = Pattern.compile("([^.\\[\\]]+)|\\[(\\d+)]");
   private static final String JSON = "application/json";

   /**
    * The schema at that path of an example of that operation, if the contract
    * gives one.
    */
   static Optional<ValueSchema> at(OpenAPI api, String operation, String path, Optional<String> status) {
      List<String> segments = segments(path);
      if (segments.size() < 3) {
         return Optional.empty();
      }
      Optional<ValueSchema> root = operation(api, operation)
            .flatMap(found -> root(found, segments.get(0) + "." + segments.get(1), segments.get(2), status));
      int first = segments.get(1).equals("parameters") ? 3 : 2;
      for (String segment : segments.subList(first, segments.size())) {
         root = root.flatMap(parent -> parent.member(segment));
      }
      return root;
   }

   /** The constraints of the contract the value breaks. */
   ConformanceFindings findings(String value) {
      return new SchemaViolations(schema).of(value);
   }

   private Optional<ValueSchema> member(String segment) {
      if (segment.startsWith("[")) {
         return Optional.ofNullable(schema.getItems()).map(items -> new ValueSchema(items, false));
      }
      return Optional.ofNullable(schema.getProperties()).map(properties -> properties.get(segment))
            .map(member -> new ValueSchema(member,
                  Optional.ofNullable(schema.getRequired()).orElse(List.of()).contains(segment)));
   }

   private static Optional<ValueSchema> root(Operation operation, String place, String name, Optional<String> status) {
      return switch (place) {
         case "request.body" -> Optional.ofNullable(operation.getRequestBody())
               .flatMap(body -> body(body.getContent(), Boolean.TRUE.equals(body.getRequired())));
         case "response.body" -> response(operation, status).flatMap(response -> body(response.getContent(), true));
         case "request.parameters" -> Optional.ofNullable(operation.getParameters()).orElse(List.of()).stream()
               .filter(parameter -> name.equals(parameter.getName())).findFirst().flatMap(ValueSchema::parameter);
         default -> Optional.empty();
      };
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

   private static Optional<ApiResponse> response(Operation operation, Optional<String> status) {
      Map<String, ApiResponse> responses = Optional.<Map<String, ApiResponse>>ofNullable(operation.getResponses())
            .orElse(Map.of());
      return status.map(responses::get).or(() -> responses.entrySet().stream()
            .filter(entry -> entry.getKey().startsWith("2")).map(Map.Entry::getValue).findFirst())
            .or(() -> responses.values().stream().findFirst());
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

   private static List<String> segments(String path) {
      Matcher matcher = SEGMENT.matcher(path);
      return matcher.results().map(segment -> segment.group(1) != null ? segment.group(1) : "[" + segment.group(2))
            .toList();
   }
}
