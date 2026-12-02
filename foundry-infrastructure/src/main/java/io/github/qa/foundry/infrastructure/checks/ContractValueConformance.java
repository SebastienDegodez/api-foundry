package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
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
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * An edited value against the schema of the contract a proposal is designed
 * from (E5.5): the contract read by swagger-parser, its references resolved;
 * the schema at the value's path in the item's operation ({@link ValueSchema});
 * the value, read as JSON or as text when it is not JSON (as
 * {@code YamlExampleCorrector} writes it), checked against it. An emptied value
 * is {@code RequiredField} when the schema requires it, {@code EmptyValue}
 * otherwise. Without contract, or at a path the schema does not describe, a
 * value that is not empty conforms. The last contracts read are kept, so that a
 * keystroke does not parse the contract again.
 */
public final class ContractValueConformance implements ValueConformance {
   private static final int CONTRACTS_KEPT = 16;
   private static final ObjectMapper YAML = new ObjectMapper(new YAMLFactory());

   private final Map<String, Optional<OpenAPI>> contracts = Collections
         .synchronizedMap(new LinkedHashMap<>(CONTRACTS_KEPT, 0.75f, true) {
            @Override
            protected boolean removeEldestEntry(Map.Entry<String, Optional<OpenAPI>> eldest) {
               return size() > CONTRACTS_KEPT;
            }
         });

   @Override
   public ConformanceFindings judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) {
      Optional<ValueSchema> schema = delivery.contract().flatMap(this::parsed).flatMap(api -> ValueSchema.at(api,
            key.operation().value(), edit.path().text(), status(delivery.files().stream().toList(), key)));
      if (edit.value().isEmpty()) {
         return found(schema.filter(ValueSchema::required).isPresent()
               ? ConformanceReason.REQUIRED_FIELD
               : ConformanceReason.EMPTY_VALUE);
      }
      return schema.map(found -> found.findings(edit.value().text())).orElseGet(ConformanceFindings::none);
   }

   private Optional<OpenAPI> parsed(SourceContract contract) {
      return contracts.computeIfAbsent(contract.content().value(), ContractValueConformance::parse);
   }

   private static Optional<OpenAPI> parse(String content) {
      ParseOptions options = new ParseOptions();
      options.setResolve(true);
      options.setResolveFully(true);
      return Optional.ofNullable(new OpenAPIV3Parser().readContents(content, null, options).getOpenAPI());
   }

   /**
    * The status the item's example answers with
    * ({@code operations.<operation>.<item name>.response.status}), empty when no
    * file tells it.
    */
   private static Optional<String> status(List<ProposedFile> files, ReviewItemKey key) {
      return files
            .stream().map(ContractValueConformance::read).map(file -> file.path("operations")
                  .path(key.operation().value()).path(key.itemName().value()).path("response").path("status"))
            .filter(JsonNode::isValueNode).map(JsonNode::asText).findFirst();
   }

   private static JsonNode read(ProposedFile file) {
      try {
         return Optional.ofNullable(YAML.readTree(file.content())).orElseGet(YAML::createObjectNode);
      } catch (JsonProcessingException unreadable) {
         return YAML.createObjectNode();
      }
   }

   private static ConformanceFindings found(ConformanceReason reason) {
      return new ConformanceFindings(List.of(new ConformanceFinding(reason, "")));
   }
}
