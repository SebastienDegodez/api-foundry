package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * A proposed APIExamples file ({@code *.examples.yaml} or
 * {@code *.ai-examples.yaml}, PRD §10) with its YAML tree, absent when the text
 * is no YAML.
 */
record ApiExamplesFile(ProposedFile file, Optional<JsonNode> tree) {
   private static final ObjectMapper YAML = new YAMLMapper();
   private static final String SUFFIX = "examples.yaml";

   static List<ApiExamplesFile> of(ProposedFiles files) {
      return files.stream().filter(file -> file.path().endsWith(SUFFIX)).map(ApiExamplesFile::read).toList();
   }

   private static ApiExamplesFile read(ProposedFile file) {
      try {
         return new ApiExamplesFile(file, Optional.ofNullable(YAML.readTree(file.content())));
      } catch (JacksonException unreadable) {
         return new ApiExamplesFile(file, Optional.empty());
      }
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
