package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractShapes;
import io.github.qa.foundry.domain.contract.ContractShape;
import io.github.qa.foundry.domain.contract.ContractVersion;
import io.github.qa.foundry.domain.contract.Facet;
import io.github.qa.foundry.domain.contract.FacetKind;
import io.github.qa.foundry.domain.contract.FactPlace;
import io.github.qa.foundry.domain.contract.ShapeFact;
import io.github.qa.foundry.domain.contract.ShapeFacts;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.swagger.v3.oas.models.Components;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.Operation;
import io.swagger.v3.oas.models.PathItem;
import io.swagger.v3.oas.models.headers.Header;
import io.swagger.v3.oas.models.media.Content;
import io.swagger.v3.oas.models.media.MediaType;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.oas.models.parameters.Parameter;
import io.swagger.v3.oas.models.parameters.RequestBody;
import io.swagger.v3.oas.models.responses.ApiResponse;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Reads the shape of an OpenAPI 3.x contract with swagger-parser (E1.14,
 * Anti-Corruption Layer): its {@code info.version}, and for each operation, its
 * parameters, request body and responses, the facts {@code diff.classifier v1}
 * compares. The parser resolves no reference, so a contract never makes Foundry
 * fetch a file or a URL: a local reference ({@code #/components/…}) is followed
 * here, a reference to another file or one already being followed (a recursive
 * schema) is left as it is.
 */
public final class SwaggerContractShapes implements ContractShapes {
   private static final ObjectMapper ROOT_READER = new YAMLMapper();
   private static final String SCHEMAS = "#/components/schemas/";
   private static final String PARAMETERS = "#/components/parameters/";
   private static final String BODIES = "#/components/requestBodies/";
   private static final String RESPONSES = "#/components/responses/";
   private static final String HEADERS = "#/components/headers/";

   @Override
   public ContractShape shape(String content) {
      if (!isOpenApi3(content)) {
         throw new ContractNotReadable();
      }
      ParseOptions options = new ParseOptions();
      options.setResolve(false);
      OpenAPI api = Optional.ofNullable(new OpenAPIV3Parser().readContents(content, null, options).getOpenAPI())
            .orElseThrow(ContractNotReadable::new);
      String version = Optional.ofNullable(api.getInfo()).map(info -> info.getVersion()).orElse("");
      return new ContractShape(new ContractVersion(version), new ShapeFacts(new Walk(api).facts()));
   }

   private static boolean isOpenApi3(String content) {
      try {
         JsonNode root = ROOT_READER.readTree(content);
         return root != null && root.path("openapi").asText().startsWith("3.");
      } catch (JacksonException unreadable) {
         return false;
      }
   }

   /** One reading of a contract: the facts, in the order of the contract. */
   private static final class Walk {
      private final OpenAPI api;
      private final Components components;
      private final List<ShapeFact> facts = new ArrayList<>();
      private final Deque<String> following = new ArrayDeque<>();

      Walk(OpenAPI api) {
         this.api = api;
         this.components = Optional.ofNullable(api.getComponents()).orElseGet(Components::new);
      }

      List<ShapeFact> facts() {
         Optional.ofNullable(api.getPaths()).ifPresent(paths -> paths.forEach(this::path));
         return facts;
      }

      private void path(String path, PathItem item) {
         item.readOperationsMap().forEach((method,
               operation) -> operation(FactPlace.of(new OperationKey(method.name() + " " + path)), item, operation));
      }

      private void operation(FactPlace place, PathItem item, Operation operation) {
         add(place, FacetKind.OPERATION);
         Map<String, Parameter> parameters = new LinkedHashMap<>();
         List.of(Optional.ofNullable(item.getParameters()), Optional.ofNullable(operation.getParameters()))
               .forEach(declared -> declared.orElse(List.of()).stream().map(this::parameter)
                     .forEach(parameter -> parameters.put(parameter.getIn() + " " + parameter.getName(), parameter)));
         parameters.values()
               .forEach(parameter -> declared(
                     place.request().then(String.valueOf(parameter.getIn())).then(String.valueOf(parameter.getName())),
                     parameter.getRequired(), parameter.getSchema()));
         Optional.ofNullable(operation.getRequestBody()).map(this::body)
               .ifPresent(body -> content(place.request().then("body"), body.getContent()));
         Optional.ofNullable(operation.getResponses()).ifPresent(
               responses -> responses.forEach((status, response) -> response(place.response(status), response)));
      }

      private void response(FactPlace place, ApiResponse declared) {
         add(place, FacetKind.RESPONSE);
         ApiResponse response = followed(declared, declared.get$ref(), RESPONSES, components.getResponses());
         Optional.ofNullable(response.getHeaders()).ifPresent(headers -> headers.forEach((name, header) -> {
            Header resolved = followed(header, header.get$ref(), HEADERS, components.getHeaders());
            declared(place.then("header").then(name), resolved.getRequired(), resolved.getSchema());
         }));
         content(place.then("body"), response.getContent());
      }

      private void declared(FactPlace place, Boolean required, Schema<?> schema) {
         add(place, FacetKind.PARAMETER);
         if (Boolean.TRUE.equals(required)) {
            add(place, FacetKind.REQUIRED);
         }
         schema(place, schema);
      }

      private Parameter parameter(Parameter declared) {
         return followed(declared, declared.get$ref(), PARAMETERS, components.getParameters());
      }

      private RequestBody body(RequestBody declared) {
         return followed(declared, declared.get$ref(), BODIES, components.getRequestBodies());
      }

      private void content(FactPlace place, Content content) {
         Optional.ofNullable(content).flatMap(media -> media.values().stream().findFirst()).map(MediaType::getSchema)
               .ifPresent(schema -> schema(place, schema));
      }

      private void schema(FactPlace place, Schema<?> schema) {
         if (schema == null) {
            return;
         }
         if (schema.get$ref() != null) {
            reference(place, schema.get$ref());
            return;
         }
         types(schema).forEach(type -> facts.add(new ShapeFact(place, new Facet(FacetKind.TYPE, type))));
         Optional.ofNullable(schema.getEnum()).orElse(List.of()).forEach(
               value -> facts.add(new ShapeFact(place, new Facet(FacetKind.ENUM_VALUE, String.valueOf(value)))));
         List<String> required = Optional.ofNullable(schema.getRequired()).orElse(List.of());
         Optional.ofNullable(schema.getProperties()).ifPresent(properties -> properties.forEach((name, property) -> {
            add(place.then(name), FacetKind.PROPERTY);
            if (required.contains(name)) {
               add(place.then(name), FacetKind.REQUIRED);
            }
            schema(place.then(name), property);
         }));
         schema(place.then("[]"), schema.getItems());
         List.of(Optional.ofNullable(schema.getAllOf()), Optional.ofNullable(schema.getOneOf()),
               Optional.ofNullable(schema.getAnyOf()))
               .forEach(members -> members.orElse(List.of()).forEach(member -> schema(place, member)));
      }

      private void reference(FactPlace place, String reference) {
         Optional<Schema> target = local(reference, SCHEMAS, components.getSchemas());
         if (target.isEmpty() || following.contains(reference)) {
            return;
         }
         following.push(reference);
         schema(place, target.get());
         following.pop();
      }

      private void add(FactPlace place, FacetKind kind) {
         facts.add(new ShapeFact(place, Facet.of(kind)));
      }

      private static List<String> types(Schema<?> schema) {
         if (schema.getTypes() != null) {
            return List.copyOf(schema.getTypes());
         }
         return Optional.ofNullable(schema.getType()).map(List::of).orElse(List.of());
      }

      /**
       * The component a local reference names, when it is one; the declared object
       * itself otherwise.
       */
      private static <T> T followed(T declared, String reference, String prefix, Map<String, T> declaredComponents) {
         return local(reference, prefix, declaredComponents).orElse(declared);
      }

      private static <T> Optional<T> local(String reference, String prefix, Map<String, T> declaredComponents) {
         return Optional.ofNullable(reference).filter(written -> written.startsWith(prefix))
               .map(written -> written.substring(prefix.length()))
               .flatMap(name -> Optional.ofNullable(declaredComponents).map(map -> map.get(name)));
      }
   }
}
