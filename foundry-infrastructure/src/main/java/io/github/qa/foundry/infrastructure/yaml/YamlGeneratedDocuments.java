package io.github.qa.foundry.infrastructure.yaml;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLGenerator;
import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.domain.design.DocumentFlag;
import io.github.qa.foundry.domain.design.DocumentMapping;
import io.github.qa.foundry.domain.design.DocumentNode;
import io.github.qa.foundry.domain.design.DocumentNumber;
import io.github.qa.foundry.domain.design.DocumentSequence;
import io.github.qa.foundry.domain.design.DocumentText;

/**
 * Writes a generated document as YAML text, keys in their order, with no
 * document start marker, every name and text quoted unless it is plain-safe
 * ({@link PlainSafeQuoting}): a name taken from traffic always reads back as
 * that name.
 */
public final class YamlGeneratedDocuments implements GeneratedDocumentWriter {
   private static final JsonNodeFactory NODES = JsonNodeFactory.instance;
   private static final ObjectMapper YAML = new ObjectMapper(YAMLFactory.builder()
         .disable(YAMLGenerator.Feature.WRITE_DOC_START_MARKER).enable(YAMLGenerator.Feature.MINIMIZE_QUOTES)
         .enable(YAMLGenerator.Feature.ALWAYS_QUOTE_NUMBERS_AS_STRINGS).disable(YAMLGenerator.Feature.SPLIT_LINES)
         .stringQuotingChecker(new PlainSafeQuoting()).build());

   @Override
   public String write(DocumentMapping document) {
      try {
         return YAML.writeValueAsString(node(document));
      } catch (JsonProcessingException unwritable) {
         throw new IllegalStateException("A generated document could not be written", unwritable);
      }
   }

   private static JsonNode node(DocumentNode node) {
      return switch (node) {
         case DocumentMapping mapping -> mapping(mapping);
         case DocumentSequence sequence -> sequence(sequence);
         case DocumentText text -> NODES.textNode(text.value());
         case DocumentNumber number -> NODES.numberNode(number.value());
         case DocumentFlag flag -> NODES.booleanNode(flag.value());
      };
   }

   private static ObjectNode mapping(DocumentMapping mapping) {
      ObjectNode object = NODES.objectNode();
      mapping.entries().forEach((key, value) -> object.set(key, node(value)));
      return object;
   }

   private static ArrayNode sequence(DocumentSequence sequence) {
      ArrayNode array = NODES.arrayNode();
      sequence.elements().forEach(element -> array.add(node(element)));
      return array;
   }
}
