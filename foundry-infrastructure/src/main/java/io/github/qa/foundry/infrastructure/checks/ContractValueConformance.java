package io.github.qa.foundry.infrastructure.checks;

import io.github.qa.foundry.infrastructure.openapi.LocalOpenApi;
import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import com.fasterxml.jackson.databind.node.NullNode;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.databind.node.TextNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.networknt.schema.Error;
import io.github.qa.foundry.domain.proposal.ConformanceFinding;
import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ConformanceReason;
import io.github.qa.foundry.domain.proposal.ProposedDelivery;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.proposal.ValueConformance;
import io.github.qa.foundry.domain.proposal.ValueEdit;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.SpecVersion;
import io.swagger.v3.parser.core.models.ParseOptions;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * An edited value against the schema of the contract a proposal is designed
 * from (E5.5). The contract is read by swagger-parser, its references and
 * combinators resolved; the value, read as JSON or as text when it is not JSON
 * (as {@code YamlExampleCorrector} writes it), is written into its root in the
 * item's example, the request or response body or the parameter, which is
 * checked against the root's schema ({@link ValueSchema},
 * {@link SchemaViolations}); only what the validator finds at the edited value
 * or under it counts, so a {@code oneOf} or an {@code allOf} holds the value as
 * it holds the whole example. An emptied value is {@code RequiredField} when
 * the schema requires it, {@code EmptyValue} otherwise. Without contract, or at
 * a root the contract does not describe, a value that is not empty conforms.
 * The last contracts read are kept, so that a keystroke does not parse the
 * contract again.
 */
public final class ContractValueConformance implements ValueConformance {
   private static final int CONTRACTS_KEPT = 16;
   private static final ObjectMapper YAML = new ObjectMapper(new YAMLFactory())
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS);
   private static final ObjectMapper JSON = new ObjectMapper()
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS, DeserializationFeature.FAIL_ON_TRAILING_TOKENS)
         .setNodeFactory(JsonNodeFactory.withExactBigDecimals(true));
   private static final String REQUIRED = "required";

   private final Map<String, Optional<OpenAPI>> contracts = Collections
         .synchronizedMap(new LinkedHashMap<>(CONTRACTS_KEPT, 0.75f, true) {
            @Override
            protected boolean removeEldestEntry(Map.Entry<String, Optional<OpenAPI>> eldest) {
               return size() > CONTRACTS_KEPT;
            }
         });

   @Override
   public ConformanceFindings judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) {
      boolean emptied = edit.value().isEmpty();
      ValuePlace place = ValuePlace.of(edit.path().text());
      JsonNode example = example(delivery.files().stream().toList(), key);
      Optional<OpenAPI> api = delivery.contract().flatMap(this::parsed);
      Optional<String> external = delivery.contract().filter(contract -> api.isEmpty())
            .flatMap(contract -> LocalOpenApi.externalReference(contract.content().value()));
      if (external.isPresent()) {
         return found(ConformanceReason.EXTERNAL_REFERENCE, external.get());
      }
      Optional<ValueSchema> root = api.filter(found -> place != null)
            .flatMap(found -> ValueSchema.root(found, key.operation().value(), place,
                  Optional.of(example.path("response").path("status")).filter(JsonNode::isValueNode)
                        .map(JsonNode::asText).map(String::strip).filter(code -> !code.isEmpty())));
      if (root.isEmpty()) {
         return emptied ? found(ConformanceReason.EMPTY_VALUE, "") : ConformanceFindings.none();
      }
      if (emptied && place.isRoot()) {
         return found(root.get().required() ? ConformanceReason.REQUIRED_FIELD : ConformanceReason.EMPTY_VALUE, "");
      }
      SchemaViolations violations = new SchemaViolations(root.get().schema(),
            api.get().getSpecVersion() == SpecVersion.V31);
      List<Error> errors = violations.of(edited(place.rootOf(example), place, emptied ? null : value(edit)));
      if (emptied) {
         return found(errors.stream()
               .anyMatch(error -> REQUIRED.equals(error.getKeyword()) && place.isParentOf(error.getInstanceLocation())
                     && place.member().equals(error.getProperty()))
                           ? ConformanceReason.REQUIRED_FIELD
                           : ConformanceReason.EMPTY_VALUE,
               "");
      }
      return new ConformanceFindings(errors.stream().filter(error -> place.holds(error.getInstanceLocation()))
            .map(error -> EditedValueFinding.of(error, place, violations)).distinct().toList());
   }

   /**
    * The root of the example with the edited value in place; without value (the
    * field emptied), the member is taken out.
    */
   private static JsonNode edited(JsonNode root, ValuePlace place, JsonNode value) {
      if (place.isRoot()) {
         return value;
      }
      JsonNode copy = root.isContainerNode() ? root.deepCopy() : JSON.createObjectNode();
      JsonNode parent = copy;
      List<String> inside = place.inside();
      for (int index = 0; index < inside.size() - 1; index++) {
         parent = child(parent, inside.get(index), inside.get(index + 1).startsWith("["));
      }
      put(parent, place.member(), value);
      return copy;
   }

   /**
    * The container a segment leads into, created a list or an object when absent.
    */
   private static JsonNode child(JsonNode parent, String segment, boolean list) {
      JsonNode existing = segment.startsWith("[") ? parent.path(index(segment)) : parent.path(segment);
      if (existing.isContainerNode()) {
         return existing;
      }
      JsonNode created = list ? JSON.createArrayNode() : JSON.createObjectNode();
      put(parent, segment, created);
      return created;
   }

   private static void put(JsonNode parent, String segment, JsonNode value) {
      if (parent instanceof ArrayNode array && segment.startsWith("[")) {
         int index = index(segment);
         while (array.size() <= index) {
            array.add(NullNode.getInstance());
         }
         array.set(index, value == null ? NullNode.getInstance() : value);
         return;
      }
      if (parent instanceof ObjectNode object && value == null) {
         object.remove(segment);
         return;
      }
      if (parent instanceof ObjectNode object) {
         object.set(segment, value);
      }
   }

   private static int index(String segment) {
      return Integer.parseInt(segment.substring(1));
   }

   /**
    * The value as JSON ({@code 0.10}, {@code "XL"}); a text when it is not wholly
    * JSON.
    */
   private static JsonNode value(ValueEdit edit) {
      String text = edit.value().text();
      try {
         return JSON.readTree(text);
      } catch (JsonProcessingException notJson) {
         return TextNode.valueOf(text);
      }
   }

   private Optional<OpenAPI> parsed(SourceContract contract) {
      return contracts.computeIfAbsent(contract.content().value(), ContractValueConformance::parse);
   }

   private static Optional<OpenAPI> parse(String content) {
      ParseOptions options = new ParseOptions();
      options.setResolve(true);
      options.setResolveFully(true);
      options.setResolveCombinators(true);
      return Optional.ofNullable(LocalOpenApi.read(content, options).getOpenAPI());
   }

   /**
    * The item's example ({@code operations.<operation>.<item name>}) in the file
    * that holds it; a missing node when none does.
    */
   private static JsonNode example(List<ProposedFile> files, ReviewItemKey key) {
      return files.stream().map(ContractValueConformance::read)
            .map(file -> file.path("operations").path(key.operation().value()).path(key.itemName().value()))
            .filter(JsonNode::isObject).findFirst().orElseGet(JSON::missingNode);
   }

   private static JsonNode read(ProposedFile file) {
      try {
         return Optional.ofNullable(YAML.readTree(file.content())).orElseGet(YAML::createObjectNode);
      } catch (JsonProcessingException unreadable) {
         return YAML.createObjectNode();
      }
   }

   private static ConformanceFindings found(ConformanceReason reason, String detail) {
      return new ConformanceFindings(List.of(new ConformanceFinding(reason, detail)));
   }
}
