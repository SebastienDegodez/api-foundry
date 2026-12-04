package io.github.qa.foundry.infrastructure.openapi;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.domain.design.AnswerTerms;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.ContractLink;
import io.github.qa.foundry.domain.design.ContractLinks;
import io.github.qa.foundry.domain.design.DeclaredParameter;
import io.github.qa.foundry.domain.design.DeclaredParameters;
import io.github.qa.foundry.domain.design.EnumeratedField;
import io.github.qa.foundry.domain.design.EnumeratedFields;
import io.github.qa.foundry.domain.design.ExampleScalars;
import io.github.qa.foundry.domain.design.LinkParameter;
import io.github.qa.foundry.domain.design.LinkTarget;
import io.github.qa.foundry.domain.design.NamedExample;
import io.github.qa.foundry.domain.design.NamedExamples;
import io.github.qa.foundry.domain.design.OperationAddress;
import io.github.qa.foundry.domain.design.OperationAnswer;
import io.github.qa.foundry.domain.design.OperationBehaviour;
import io.github.qa.foundry.domain.design.OperationFacts;
import io.github.qa.foundry.domain.design.ParameterPlace;
import io.github.qa.foundry.domain.design.SuccessStatus;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowOperation;
import io.github.qa.foundry.domain.design.WorkflowOperations;
import io.github.qa.foundry.domain.design.WorkflowSource;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.Operation;
import io.swagger.v3.oas.models.PathItem;
import io.swagger.v3.oas.models.examples.Example;
import io.swagger.v3.oas.models.links.Link;
import io.swagger.v3.oas.models.media.MediaType;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.oas.models.parameters.Parameter;
import io.swagger.v3.oas.models.responses.ApiResponse;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import java.util.Iterator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Objects;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;

/**
 * Reads with swagger-parser what an Arazzo workflow needs from an OpenAPI 3.x
 * contract (Anti-Corruption Layer, E3.2, E3.4): each operation's key,
 * operationId and declared parameters, its first {@code 2xx} status, the
 * enumerated top-level properties of that success body, the {@code links} of
 * that success response (by {@code operationId} or local {@code operationRef})
 * and its named examples with the scalar values of their parameters and success
 * body by JSON pointer. A hostile contract is bounded:
 * {@value #MOST_OPERATIONS} operations, {@value #MOST_EXAMPLES} examples an
 * operation, {@value #MOST_SCALARS} scalars an example read to depth
 * {@value #DEEPEST}, {@value #MOST_LINKS} links of {@value #MOST_LINKS}
 * parameters, {@value #MOST_FIELDS} enumerated fields of {@value #MOST_VALUES}
 * values; anything past is not read.
 */
public final class SwaggerWorkflowContracts implements WorkflowContracts {
   static final int MOST_OPERATIONS = 500;
   static final int MOST_EXAMPLES = 50;
   static final int MOST_SCALARS = 200;
   static final int DEEPEST = 16;
   static final int MOST_LINKS = 20;
   static final int MOST_FIELDS = 200;
   static final int MOST_VALUES = 100;
   private static final int LONGEST_NAME = 64;
   private static final String LOCAL_PATHS = "#/paths/";
   private static final ObjectMapper JSON = new ObjectMapper();

   @Override
   public WorkflowContract read(ContractDocument document) {
      ParseOptions options = new ParseOptions();
      options.setResolve(true);
      options.setResolveFully(true);
      OpenAPI api;
      try {
         api = new OpenAPIV3Parser().readContents(document.content(), null, options).getOpenAPI();
      } catch (RuntimeException unreadable) {
         throw new ContractNotSupported(document.name());
      }
      if (api == null || api.getOpenapi() == null || !api.getOpenapi().startsWith("3.")) {
         throw new ContractNotSupported(document.name());
      }
      return new WorkflowContract(source(api, document), new WorkflowOperations(operations(api)));
   }

   /** {@code order-api} and {@code ../order-api-1.3.yaml}, in plain ASCII. */
   private static WorkflowSource source(OpenAPI api, ContractDocument document) {
      String title = Optional.ofNullable(api.getInfo()).map(info -> info.getTitle()).orElse("");
      String name = plain(title.toLowerCase(Locale.ROOT), "[^a-z0-9_]+");
      String file = plain(document.name().substring(document.name().lastIndexOf('/') + 1), "[^A-Za-z0-9._]+");
      return new WorkflowSource(name.isEmpty() ? "contract" : name, "../" + (file.isEmpty() ? "contract.yaml" : file));
   }

   private static String plain(String text, String outside) {
      String plain = text.replaceAll(outside, "-").replaceAll("^-+|-+$", "");
      return plain.substring(0, Math.min(LONGEST_NAME, plain.length()));
   }

   private static List<WorkflowOperation> operations(OpenAPI api) {
      Map<String, PathItem> paths = Optional.<Map<String, PathItem>>ofNullable(api.getPaths()).orElse(Map.of());
      return paths.entrySet().stream().filter(path -> path.getValue() != null)
            .flatMap(path -> path.getValue().readOperationsMap().entrySet().stream().map(
                  operation -> operation(path.getKey(), path.getValue(), operation.getKey(), operation.getValue())))
            .limit(MOST_OPERATIONS).toList();
   }

   private static WorkflowOperation operation(String path, PathItem item, PathItem.HttpMethod method,
         Operation operation) {
      List<Parameter> parameters = parameters(item, operation);
      Optional<Map.Entry<String, ApiResponse>> success = success(operation);
      Optional<MediaType> body = success.flatMap(response -> media(response.getValue()));
      return new WorkflowOperation(new OperationKey(method.name() + " " + path), new OperationFacts(
            new OperationAddress(Optional.ofNullable(operation.getOperationId()),
                  new DeclaredParameters(
                        parameters.stream().flatMap(parameter -> declared(parameter).stream()).toList())),
            new OperationBehaviour(
                  new OperationAnswer(success.map(response -> new SuccessStatus(Integer.parseInt(response.getKey()))),
                        new AnswerTerms(
                              new EnumeratedFields(body.map(SwaggerWorkflowContracts::fields).orElse(List.of())),
                              new ContractLinks(
                                    success.map(response -> links(response.getValue())).orElse(List.of())))),
                  new NamedExamples(body.map(media -> examples(media, parameters)).orElse(List.of())))));
   }

   /**
    * The path's parameters, then the operation's, the operation's winning by name
    * and place.
    */
   private static List<Parameter> parameters(PathItem item, Operation operation) {
      Map<String, Parameter> parameters = new LinkedHashMap<>();
      Stream.concat(Optional.ofNullable(item.getParameters()).orElse(List.of()).stream(),
            Optional.ofNullable(operation.getParameters()).orElse(List.of()).stream())
            .filter(parameter -> parameter != null && parameter.getName() != null && parameter.getIn() != null)
            .limit(MOST_FIELDS)
            .forEach(parameter -> parameters.put(parameter.getIn() + " " + parameter.getName(), parameter));
      return List.copyOf(parameters.values());
   }

   private static Optional<DeclaredParameter> declared(Parameter parameter) {
      return Stream.of(ParameterPlace.values()).filter(place -> place.code().equals(parameter.getIn())).findFirst()
            .map(place -> new DeclaredParameter(parameter.getName(), place));
   }

   private static Optional<Map.Entry<String, ApiResponse>> success(Operation operation) {
      return Optional.ofNullable(operation.getResponses()).stream().flatMap(responses -> responses.entrySet().stream())
            .filter(response -> response.getKey() != null && response.getKey().matches("2\\d\\d")
                  && response.getValue() != null)
            .min(Map.Entry.comparingByKey());
   }

   private static Optional<MediaType> media(ApiResponse response) {
      return Optional.ofNullable(response.getContent())
            .flatMap(content -> Optional.ofNullable(content.get("application/json"))
                  .or(() -> content.values().stream().filter(Objects::nonNull).findFirst()));
   }

   @SuppressWarnings("rawtypes")
   private static List<EnumeratedField> fields(MediaType media) {
      Map<String, Schema> properties = Optional.ofNullable(media.getSchema()).map(Schema::getProperties)
            .map(found -> (Map<String, Schema>) found).orElse(Map.of());
      return properties.entrySet().stream()
            .filter(property -> property.getValue() != null && property.getValue().getEnum() != null).limit(MOST_FIELDS)
            .map(property -> new EnumeratedField(property.getKey(), ((List<?>) property.getValue().getEnum()).stream()
                  .filter(Objects::nonNull).limit(MOST_VALUES).map(String::valueOf).toList()))
            .toList();
   }

   private static List<ContractLink> links(ApiResponse response) {
      return Optional.ofNullable(response.getLinks()).orElse(Map.of()).values().stream().filter(Objects::nonNull)
            .limit(MOST_LINKS)
            .map(link -> new ContractLink(target(link),
                  Optional.ofNullable(link.getParameters()).orElse(Map.of()).entrySet().stream()
                        .filter(parameter -> parameter.getKey() != null && parameter.getValue() != null)
                        .limit(MOST_LINKS)
                        .map(parameter -> new LinkParameter(parameter.getKey(), String.valueOf(parameter.getValue())))
                        .toList()))
            .toList();
   }

   /**
    * By operationId, or by a local operationRef:
    * {@code #/paths/~1orders~1{orderId}/get}.
    */
   private static LinkTarget target(Link link) {
      Optional<OperationKey> operation = Optional.ofNullable(link.getOperationRef())
            .filter(reference -> reference.startsWith(LOCAL_PATHS) && reference.lastIndexOf('/') > LOCAL_PATHS.length())
            .map(reference -> new OperationKey(
                  reference.substring(reference.lastIndexOf('/') + 1).toUpperCase(Locale.ROOT) + " "
                        + reference.substring(LOCAL_PATHS.length(), reference.lastIndexOf('/')).replace("~1", "/")
                              .replace("~0", "~")));
      return new LinkTarget(Optional.ofNullable(link.getOperationId()), operation);
   }

   private static List<NamedExample> examples(MediaType media, List<Parameter> parameters) {
      return Optional.ofNullable(media.getExamples()).orElse(Map.of()).entrySet().stream()
            .filter(example -> example.getKey() != null && example.getValue() != null).limit(MOST_EXAMPLES)
            .map(example -> new NamedExample(example.getKey(),
                  new ExampleScalars(parameterValues(example.getKey(), parameters), body(example.getValue()))))
            .toList();
   }

   private static SequencedMap<String, String> parameterValues(String name, List<Parameter> parameters) {
      SequencedMap<String, String> values = new LinkedHashMap<>();
      parameters.stream().filter(parameter -> parameter.getExamples() != null)
            .forEach(parameter -> Optional.ofNullable(parameter.getExamples().get(name)).map(Example::getValue)
                  .map(JSON::valueToTree).map(JsonNode.class::cast).filter(JsonNode::isValueNode)
                  .ifPresent(value -> values.put(parameter.getName(), value.asText())));
      return values;
   }

   private static SequencedMap<String, String> body(Example example) {
      SequencedMap<String, String> scalars = new LinkedHashMap<>();
      Optional.ofNullable(example.getValue()).map(JSON::valueToTree).map(JsonNode.class::cast)
            .ifPresent(tree -> flatten("", tree, 0, scalars));
      return scalars;
   }

   private static void flatten(String pointer, JsonNode node, int depth, SequencedMap<String, String> scalars) {
      if (scalars.size() >= MOST_SCALARS || depth > DEEPEST) {
         return;
      }
      if (node.isValueNode()) {
         scalars.put(pointer, node.asText());
         return;
      }
      if (node.isArray()) {
         for (int index = 0; index < node.size() && scalars.size() < MOST_SCALARS; index++) {
            flatten(pointer + "/" + index, node.get(index), depth + 1, scalars);
         }
         return;
      }
      Iterator<Map.Entry<String, JsonNode>> fields = node.fields();
      while (fields.hasNext() && scalars.size() < MOST_SCALARS) {
         Map.Entry<String, JsonNode> field = fields.next();
         flatten(pointer + "/" + field.getKey().replace("~", "~0").replace("/", "~1"), field.getValue(), depth + 1,
               scalars);
      }
   }
}
