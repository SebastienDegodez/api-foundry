package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.core.StreamReadFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * A proposed APIExamples file ({@code *.examples.yaml},
 * {@code *.ai-examples.yaml} or their {@code .yml} spelling, PRD §10) with its
 * YAML mapping, or why it has none: no text, a root that is no mapping, a key
 * written twice, no YAML.
 */
record ApiExamplesFile(ProposedFile file, Optional<JsonNode> tree, Optional<String> unreadable) {
   private static final ObjectMapper YAML = YAMLMapper.builder().enable(StreamReadFeature.STRICT_DUPLICATE_DETECTION)
         .build();
   private static final List<String> SUFFIXES = List.of(".examples.yaml", ".examples.yml", ".ai-examples.yaml",
         ".ai-examples.yml");

   /** Whether the path names an APIExamples file. */
   static boolean isApiExamples(ProposedFile file) {
      return SUFFIXES.stream().anyMatch(file.path()::endsWith);
   }

   static List<ApiExamplesFile> of(ProposedFiles files) {
      return files.stream().filter(ApiExamplesFile::isApiExamples).map(ApiExamplesFile::read).toList();
   }

   private static ApiExamplesFile read(ProposedFile file) {
      try {
         JsonNode root = YAML.readTree(file.content());
         if (root == null || root.isMissingNode() || root.isNull()) {
            return unreadable(file, "the file is empty");
         }
         if (!root.isObject()) {
            return unreadable(file, "the root is not a mapping");
         }
         return new ApiExamplesFile(file, Optional.of(root), Optional.empty());
      } catch (JacksonException notYaml) {
         return unreadable(file, notYaml.getOriginalMessage());
      }
   }

   private static ApiExamplesFile unreadable(ProposedFile file, String why) {
      return new ApiExamplesFile(file, Optional.empty(), Optional.of(why));
   }

   String path() {
      return file.path();
   }

   /** The operation keys ({@code VERB /path}), in file order. */
   List<String> operationKeys() {
      return tree.map(root -> root.path("operations")).filter(JsonNode::isObject).map(ApiExamplesFile::names)
            .orElse(List.of());
   }

   private static List<String> names(JsonNode operations) {
      List<String> keys = new ArrayList<>();
      operations.fieldNames().forEachRemaining(keys::add);
      return keys;
   }
}
