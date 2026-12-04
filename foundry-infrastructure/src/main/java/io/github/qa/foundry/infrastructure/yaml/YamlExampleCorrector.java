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
import io.github.qa.foundry.domain.proposal.CorrectedPathNotWritable;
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
   private static final ObjectMapper JSON = new ObjectMapper()
         .enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS, DeserializationFeature.FAIL_ON_TRAILING_TOKENS)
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
      write(example, correction.path().text(), value(correction.value().text()));
      return new ProposedFile(file.path(), HeaderComment.of(file.content()) + text(content));
   }

   /** The names and indexes of a path: {@code response.body[0].name}. */
   private static List<String> segments(String path) {
      Matcher matcher = SEGMENT.matcher(path);
      return matcher.results().map(segment -> segment.group(1) != null ? segment.group(1) : "[" + segment.group(2))
            .toList();
   }

   /**
    * Writes the value at the path; a path through a value that holds no member, or
    * past the end of a list, is refused before anything is written.
    */
   private static void write(JsonNode node, String path, JsonNode value) {
      List<String> segments = segments(path);
      JsonNode parent = node;
      for (String segment : segments.subList(0, segments.size() - 1)) {
         parent = child(parent, segment, path);
      }
      set(parent, segments.get(segments.size() - 1), value, path);
   }

   private static JsonNode child(JsonNode parent, String segment, String path) {
      if (parent instanceof ArrayNode array) {
         return array.get(index(array, segment, path));
      }
      ObjectNode object = object(parent, segment, path);
      if (!object.has(segment)) {
         object.putObject(segment);
      }
      return object.get(segment);
   }

   private static void set(JsonNode parent, String segment, JsonNode value, String path) {
      if (parent instanceof ArrayNode array) {
         array.set(index(array, segment, path), value);
         return;
      }
      object(parent, segment, path).set(segment, value);
   }

   /** The object a name leads into; a list or a scalar holds no member. */
   private static ObjectNode object(JsonNode parent, String segment, String path) {
      if (parent instanceof ObjectNode object && !segment.startsWith("[")) {
         return object;
      }
      throw new CorrectedPathNotWritable(path);
   }

   /** The position an index names in a list, within its bounds. */
   private static int index(ArrayNode array, String segment, String path) {
      int index = segment.startsWith("[") ? Integer.parseInt(segment.substring(1)) : -1;
      if (index < 0 || index >= array.size()) {
         throw new CorrectedPathNotWritable(path);
      }
      return index;
   }

   /**
    * The value as JSON ({@code 0.10}, {@code "XL"}); text when it is not wholly
    * JSON ({@code 12 monkeys} stays a text, never the number 12).
    */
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
