package io.github.qa.foundry.infrastructure.yaml;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLGenerator;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.RejectionFilter;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import java.io.UncheckedIOException;
import java.util.List;

/**
 * Takes the examples of rejected items out of APIExamples {@code v1alpha1}
 * files (E1.13): {@code operations.<VERB /path>.<item name>} is removed, and an
 * operation left without example with it. A file that holds no rejected example
 * is delivered byte for byte as proposed; an edited one is written in the style
 * of {@link YamlApiExamplesWriter}.
 */
public final class YamlRejectionFilter implements RejectionFilter {
   private static final ObjectMapper YAML = new ObjectMapper(YAMLFactory.builder()
         .disable(YAMLGenerator.Feature.WRITE_DOC_START_MARKER).enable(YAMLGenerator.Feature.MINIMIZE_QUOTES)
         .enable(YAMLGenerator.Feature.ALWAYS_QUOTE_NUMBERS_AS_STRINGS).build())
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .setNodeFactory(JsonNodeFactory.withExactBigDecimals(true));

   @Override
   public ProposedFiles withoutRejected(ProposedFiles files, List<ReviewItemKey> rejected) {
      return new ProposedFiles(files.stream().map(file -> without(file, rejected)).toList());
   }

   private static ProposedFile without(ProposedFile file, List<ReviewItemKey> rejected) {
      List<ReviewItemKey> held = rejected.stream().filter(key -> holds(file, key)).toList();
      if (held.isEmpty()) {
         return file;
      }
      ObjectNode content = read(file);
      ObjectNode operations = (ObjectNode) content.get("operations");
      held.forEach(key -> remove(operations, key));
      return new ProposedFile(file.path(), HeaderComment.of(file.content()) + write(content));
   }

   private static boolean holds(ProposedFile file, ReviewItemKey key) {
      return operation(read(file).path("operations"), key).has(key.itemName().value());
   }

   private static JsonNode operation(JsonNode operations, ReviewItemKey key) {
      return operations.path(key.operation().value());
   }

   private static void remove(ObjectNode operations, ReviewItemKey key) {
      ((ObjectNode) operations.get(key.operation().value())).remove(key.itemName().value());
      if (operations.get(key.operation().value()).isEmpty()) {
         operations.remove(key.operation().value());
      }
   }

   private static ObjectNode read(ProposedFile file) {
      try {
         JsonNode content = YAML.readTree(file.content());
         return content instanceof ObjectNode object ? object : YAML.createObjectNode();
      } catch (JsonProcessingException unreadable) {
         return YAML.createObjectNode();
      }
   }

   private static String write(ObjectNode content) {
      try {
         return YAML.writeValueAsString(content);
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
