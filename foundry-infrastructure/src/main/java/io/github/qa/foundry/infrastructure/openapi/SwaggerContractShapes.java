package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractNotReadable.Reason;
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
import org.yaml.snakeyaml.LoaderOptions;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

/**
 * Reads the shape of an OpenAPI 3.x contract with swagger-parser (E1.14,
 * Anti-Corruption Layer): its {@code info.version}, and for each operation, its
 * parameters, request body and responses, the facts {@code diff.classifier v1}
 * compares. The parser resolves no reference, so a contract never makes Foundry
 * fetch a file or a URL: a local reference ({@code #/components/…}) is followed
 * here, a reference to another file or one already being followed (a recursive
 * schema) is left as it is, a local reference that names nothing is a fact of
 * its own. A contract whose shape would hold more facts than four per character
 * of its text, or than a limit whatever its length (a schema referenced again
 * and again, a reference chain deeper than its budget), is refused as too
 * large: its shape is never expanded without bound.
 */
public final class SwaggerContractShapes implements ContractShapes {
   private final long factLimit;

   /**
    * The largest text compared: swagger-parser reads no YAML beyond its own
    * {@code maxYamlCodePoints} (3 MiB unless the JVM is told otherwise), so a
    * larger contract, audited up to 8 MiB, is refused here as too large rather
    * than as unreadable.
    */
   private static final int CODE_POINT_LIMIT = 3 * 1024 * 1024;
   /** The facts a shape may hold per character of its text, and at least. */
   private static final int FACTS_PER_CHARACTER = 4;
   private static final int FACT_ALLOWANCE = 10_000;
   /**
    * The most facts a shape holds whatever the length of its text, so a contract
    * padded with text cannot buy itself a shape larger than the heap.
    */
   public static final int FACT_LIMIT = 250_000;
   /** The deepest place a shape holds. */
   private static final int DEPTH_LIMIT = 64;
   private static final ObjectMapper ROOT_READER = new YAMLMapper(
         YAMLFactory.builder().loaderOptions(loaderOptions()).build());
   private static final String SCHEMAS = "#/components/schemas/";
   private static final String PARAMETERS = "#/components/parameters/";
   private static final String BODIES = "#/components/requestBodies/";
   private static final String RESPONSES = "#/components/responses/";
   private static final String HEADERS = "#/components/headers/";
   private static final String NULL = "null";

   public SwaggerContractShapes() {
      this(FACT_LIMIT);
   }

   /** A reader whose shapes hold at most this many facts. */
   public SwaggerContractShapes(long factLimit) {
      this.factLimit = factLimit;
   }

   @Override
   public ContractShape shape(String content) {
      if (content.codePointCount(0, content.length()) > CODE_POINT_LIMIT) {
         throw new ContractNotReadable(Reason.TOO_LARGE);
      }
      if (!isOpenApi3(content)) {
         throw new ContractNotReadable();
      }
      try {
         ParseOptions options = new ParseOptions();
         options.setResolve(false);
         OpenAPI api = Optional.ofNullable(new OpenAPIV3Parser().readContents(content, null, options).getOpenAPI())
               .orElseThrow(ContractNotReadable::new);
         String version = Optional.ofNullable(api.getInfo()).map(info -> info.getVersion()).orElse("");
         long budget = Math.min((long) FACTS_PER_CHARACTER * content.length() + FACT_ALLOWANCE, factLimit);
         return new ContractShape(new ContractVersion(version), new ShapeFacts(new Walk(api, budget).facts()));
      } catch (ContractNotReadable refused) {
         throw refused;
      } catch (RuntimeException | StackOverflowError unreadable) {
         throw new ContractNotReadable(unreadable);
      }
   }

   private static boolean isOpenApi3(String content) {
      try {
         JsonNode root = ROOT_READER.readTree(content);
         return root != null && root.path("openapi").asText().startsWith("3.");
      } catch (JacksonException unreadable) {
         return false;
      }
   }

   private static LoaderOptions loaderOptions() {
      LoaderOptions options = new LoaderOptions();
      options.setCodePointLimit(CODE_POINT_LIMIT);
      return options;
   }

   /** One reading of a contract: the facts, in the order of the contract. */
   private static final class Walk {
      private final OpenAPI api;
      private final Components components;
      private final long budget;
      private final List<ShapeFact> facts = new ArrayList<>();
      private final Deque<String> following = new ArrayDeque<>();

      Walk(OpenAPI api, long budget) {
         this.api = api;
         this.components = Optional.ofNullable(api.getComponents()).orElseGet(Components::new);
         this.budget = budget;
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
         Map<List<String>, Parameter> parameters = new LinkedHashMap<>();
         List.of(Optional.ofNullable(item.getParameters()), Optional.ofNullable(operation.getParameters()))
               .forEach(declared -> declared.orElse(List.of())
                     .forEach(parameter -> parameters.put(parameterPlace(parameter), parameter(parameter))));
         parameters.forEach((segments, parameter) -> declared(
               segments.stream().reduce(place.request(), FactPlace::then, (first, second) -> second),
               parameter.getRequired(), parameter.getSchema()));
         Optional.ofNullable(operation.getRequestBody()).map(this::body).ifPresent(body -> {
            FactPlace requested = place.request().then("body");
            add(requested, FacetKind.BODY);
            if (Boolean.TRUE.equals(body.getRequired())) {
               add(requested, FacetKind.REQUIRED);
            }
            content(requested, body.getContent());
         });
         Optional.ofNullable(operation.getResponses()).ifPresent(
               responses -> responses.forEach((status, response) -> response(place.response(status), response)));
      }

      /**
       * Where a parameter sits: its place and name ({@code query}, {@code limit}); a
       * reference to another file is its own place, never followed.
       */
      private List<String> parameterPlace(Parameter declared) {
         Parameter parameter = parameter(declared);
         if (parameter.getIn() == null || parameter.getName() == null) {
            return List.of("$ref", String.valueOf(declared.get$ref()));
         }
         return List.of(parameter.getIn(), parameter.getName());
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
         schema(place, schema, Set.of());
      }

      private Parameter parameter(Parameter declared) {
         return followed(declared, declared.get$ref(), PARAMETERS, components.getParameters());
      }

      private RequestBody body(RequestBody declared) {
         return followed(declared, declared.get$ref(), BODIES, components.getRequestBodies());
      }

      private void content(FactPlace place, Content content) {
         Optional.ofNullable(content).flatMap(media -> media.values().stream().findFirst()).map(MediaType::getSchema)
               .ifPresent(schema -> {
                  add(place, FacetKind.BODY);
                  schema(place, schema, Set.of());
               });
      }

      /**
       * The facts of a schema at its place; {@code required} names the properties the
       * schema holding this one through {@code allOf} requires.
       */
      private void schema(FactPlace place, Schema<?> schema, Set<String> required) {
         if (schema == null) {
            return;
         }
         if (place.segments().size() > DEPTH_LIMIT) {
            throw new ContractNotReadable(Reason.TOO_LARGE);
         }
         if (schema.get$ref() != null) {
            reference(place, schema.get$ref(), required);
            return;
         }
         Set<String> requiredHere = Stream.concat(
               Stream.concat(required.stream(), Optional.ofNullable(schema.getRequired()).orElse(List.of()).stream()),
               members(schema.getAllOf()).stream().flatMap(this::requiredOf)).collect(Collectors.toSet());
         List<String> types = types(schema);
         if (types.stream().anyMatch(type -> !NULL.equals(type))) {
            add(place, FacetKind.TYPED);
         }
         types.forEach(type -> add(place, type));
         Optional.ofNullable(schema.getEnum()).ifPresent(values -> {
            add(place, FacetKind.ENUMERATION);
            values.forEach(
                  value -> facts(new ShapeFact(place, new Facet(FacetKind.ENUM_VALUE, String.valueOf(value)))));
         });
         Optional.ofNullable(schema.getProperties()).ifPresent(properties -> properties.forEach((name, property) -> {
            add(place.then(name), FacetKind.PROPERTY);
            if (requiredHere.contains(name)) {
               add(place.then(name), FacetKind.REQUIRED);
            }
            schema(place.then(name), property, Set.of());
         }));
         schema(place.then("[]"), schema.getItems(), Set.of());
         members(schema.getAllOf()).forEach(member -> schema(place, member, requiredHere));
         alternatives(place, "oneOf", schema.getOneOf());
         alternatives(place, "anyOf", schema.getAnyOf());
      }

      /**
       * Each alternative of {@code oneOf} or {@code anyOf} at a place of its own
       * ({@code [oneOf]} › {@code Paypal}), named by the schema it references or its
       * rank, so an alternative removed or added holds its facts.
       */
      private void alternatives(FactPlace place, String keyword, List<Schema> alternatives) {
         List<Schema> listed = members(alternatives);
         for (int rank = 0; rank < listed.size(); rank++) {
            Schema<?> alternative = listed.get(rank);
            String name = Optional.ofNullable(alternative.get$ref()).map(Walk::named).orElse("#" + rank);
            FactPlace own = place.alternative(keyword, name);
            facts(new ShapeFact(own, new Facet(FacetKind.ALTERNATIVE, name)));
            schema(own, alternative, Set.of());
         }
      }

      /**
       * The properties a member of {@code allOf} requires, through its reference too.
       */
      private Stream<String> requiredOf(Schema<?> member) {
         Schema<?> resolved = Optional.ofNullable(member.get$ref())
               .flatMap(reference -> local(reference, SCHEMAS, components.getSchemas())).map(Schema.class::cast)
               .orElse(member);
         return Optional.ofNullable(resolved.getRequired()).orElse(List.of()).stream();
      }

      private void reference(FactPlace place, String reference, Set<String> required) {
         Optional<Schema> target = local(reference, SCHEMAS, components.getSchemas());
         if (target.isEmpty() && reference.startsWith("#")) {
            facts(new ShapeFact(place, new Facet(FacetKind.UNRESOLVED, reference)));
         }
         if (target.isEmpty()) {
            return;
         }
         facts(new ShapeFact(place, new Facet(FacetKind.NAMED, named(reference))));
         if (following.contains(reference)) {
            return;
         }
         if (following.size() >= DEPTH_LIMIT) {
            throw new ContractNotReadable(Reason.TOO_LARGE);
         }
         following.push(reference);
         schema(place, target.get(), required);
         following.pop();
      }

      private void add(FactPlace place, FacetKind kind) {
         facts(new ShapeFact(place, Facet.of(kind)));
      }

      /**
       * A type; {@code null} (3.1) or {@code nullable} (3.0) is the nullable fact.
       */
      private void add(FactPlace place, String type) {
         if (NULL.equals(type)) {
            add(place, FacetKind.NULLABLE);
            return;
         }
         facts(new ShapeFact(place, new Facet(FacetKind.TYPE, type)));
      }

      private void facts(ShapeFact fact) {
         if (facts.size() >= budget) {
            throw new ContractNotReadable(Reason.TOO_LARGE);
         }
         facts.add(fact);
      }

      /** The name a reference gives its schema: {@code Order}. */
      private static String named(String reference) {
         return reference.substring(reference.lastIndexOf('/') + 1);
      }

      private static List<Schema> members(List<Schema> members) {
         return Optional.ofNullable(members).orElse(List.of());
      }

      private static List<String> types(Schema<?> schema) {
         List<String> types = new ArrayList<>();
         if (schema.getTypes() != null) {
            types.addAll(schema.getTypes());
         }
         Optional.ofNullable(schema.getType()).filter(type -> !types.contains(type)).ifPresent(types::add);
         if (Boolean.TRUE.equals(schema.getNullable())) {
            types.add(NULL);
         }
         return types;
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
