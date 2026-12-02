package io.github.qa.foundry.infrastructure.yaml;

import com.fasterxml.jackson.core.JsonProcessingException;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.node.ArrayNode;
import com.fasterxml.jackson.databind.node.JsonNodeFactory;
import com.fasterxml.jackson.databind.node.ObjectNode;
import com.fasterxml.jackson.databind.node.TextNode;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import com.fasterxml.jackson.dataformat.yaml.YAMLGenerator;
import io.github.qa.foundry.domain.proposal.Correction;
import io.github.qa.foundry.domain.proposal.ExampleCorrector;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import java.io.UncheckedIOException;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Writes a correction into the example of an item of APIExamples
 * {@code v1alpha1} files (E5.1): the value at the correction's path
 * ({@code request.body.price}, {@code response.body[0].name}) under
 * {@code operations.<VERB /path>.<item name>} becomes the new value, read as
 * JSON, or as text when it is not JSON. A file that does not hold the item is
 * delivered byte for byte as proposed; an edited one is written in the style of
 * {@link YamlApiExamplesWriter}.
 */
public final class YamlExampleCorrector implements ExampleCorrector {
   private static final Pattern SEGMENT = Pattern.compile("([^.\\[\\]]+)|\\[(\\d+)]");
   private static final JsonNodeFactory NODES = JsonNodeFactory.withExactBigDecimals(true);
   private static final ObjectMapper JSON = new ObjectMapper().enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .setNodeFactory(NODES);
   private static final ObjectMapper YAML = new ObjectMapper(YAMLFactory.builder()
         .disable(YAMLGenerator.Feature.WRITE_DOC_START_MARKER).enable(YAMLGenerator.Feature.MINIMIZE_QUOTES)
         .enable(YAMLGenerator.Feature.ALWAYS_QUOTE_NUMBERS_AS_STRINGS).build())
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS).setNodeFactory(NODES);

   @Override
   public ProposedFiles corrected(ProposedFiles files, ReviewItemKey key, Correction correction) {
      return new ProposedFiles(files.stream().map(file -> corrected(file, key, correction)).toList());
   }

   private static ProposedFile corrected(ProposedFile file, ReviewItemKey key, Correction correction) {
      ObjectNode content = read(file);
      JsonNode example = content.path("operations").path(key.operation().value()).path(key.itemName().value());
      if (!example.isObject()) {
         return file;
      }
      write(example, segments(correction.path()), value(correction.value()));
      return new ProposedFile(file.path(), text(content));
   }

   /** The names and indexes of a path: {@code response.body[0].name}. */
   private static List<String> segments(String path) {
      Matcher matcher = SEGMENT.matcher(path);
      return matcher.results().map(segment -> segment.group(1) != null ? segment.group(1) : "[" + segment.group(2))
            .toList();
   }

   private static void write(JsonNode node, List<String> segments, JsonNode value) {
      JsonNode parent = node;
      for (String segment : segments.subList(0, segments.size() - 1)) {
         parent = child(parent, segment);
      }
      set(parent, segments.get(segments.size() - 1), value);
   }

   private static JsonNode child(JsonNode parent, String segment) {
      if (parent instanceof ArrayNode array) {
         return array.get(index(segment));
      }
      ObjectNode object = (ObjectNode) parent;
      if (!object.has(segment)) {
         object.putObject(segment);
      }
      return object.get(segment);
   }

   private static void set(JsonNode parent, String segment, JsonNode value) {
      if (parent instanceof ArrayNode array) {
         array.set(index(segment), value);
         return;
      }
      ((ObjectNode) parent).set(segment, value);
   }

   private static int index(String segment) {
      return Integer.parseInt(segment.substring(1));
   }

   /** The value as JSON ({@code 0.10}, {@code "XL"}); text when it is not JSON. */
   private static JsonNode value(String text) {
      try {
         return JSON.readTree(text);
      } catch (JsonProcessingException notJson) {
         return TextNode.valueOf(text);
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

   private static String text(ObjectNode content) {
      try {
         return YAML.writeValueAsString(content);
      } catch (JsonProcessingException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
   }
}
