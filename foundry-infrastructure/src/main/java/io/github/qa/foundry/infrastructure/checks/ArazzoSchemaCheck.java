package io.github.qa.foundry.infrastructure.checks;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.core.StreamReadFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLMapper;
import com.networknt.schema.InputFormat;
import com.networknt.schema.Schema;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import io.github.qa.foundry.domain.proposal.CheckFinding;
import io.github.qa.foundry.domain.proposal.CheckResult;
import io.github.qa.foundry.domain.proposal.DeliveryCheck;
import io.github.qa.foundry.domain.proposal.FindingReason;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.regex.MatchResult;
import java.util.regex.Pattern;
import java.util.stream.Stream;
import java.util.stream.StreamSupport;

/**
 * The Arazzo files ({@code *.arazzo.yaml}, {@code .yml} or {@code .json}, PRD
 * §10) against the Arazzo JSON schema of the OpenAPI Initiative (E3.3), then
 * what the schema cannot say: each workflow id once, each step id once in its
 * workflow, and each {@code $steps.<step>.outputs.<name>} naming an output an
 * earlier step of the workflow declares. Microcks does not import Arazzo (§14
 * H8): this check is the only proof of a workflow's structure.
 */
final class ArazzoSchemaCheck {
   private static final String SCHEMA_RESOURCE = "schema/arazzo-1.0-schema-2024-08-01.json";
   private static final List<String> SUFFIXES = List.of(".arazzo.yaml", ".arazzo.yml", ".arazzo.json");
   private static final ObjectMapper YAML = YAMLMapper.builder().enable(StreamReadFeature.STRICT_DUPLICATE_DETECTION)
         .build();
   private static final Pattern STEP_OUTPUT = Pattern
         .compile("\\$steps\\.([A-Za-z0-9_\\-]+)\\.outputs\\.([A-Za-z0-9.\\-_]+)");

   private final Schema schema = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_2020_12)
         .getSchema(resource(), InputFormat.JSON);

   /** Whether the path names an Arazzo file. */
   static boolean isArazzo(ProposedFile file) {
      return SUFFIXES.stream().anyMatch(file.path()::endsWith);
   }

   /** The Arazzo files of the delivery; passed when it holds none. */
   CheckResult check(ProposedFiles delivered) {
      return new CheckResult(DeliveryCheck.ARAZZO_VALID,
            delivered.stream().filter(ArazzoSchemaCheck::isArazzo).flatMap(this::findings).toList());
   }

   private Stream<CheckFinding> findings(ProposedFile file) {
      JsonNode root;
      try {
         root = YAML.readTree(file.content());
      } catch (JacksonException unreadable) {
         return Stream.of(violation(file, "/ : not YAML"));
      }
      if (root == null || !root.isObject()) {
         return Stream.of(violation(file, "/ : not a mapping"));
      }
      List<CheckFinding> schemaFindings = new SchemaErrors(schema.validate(file.content(), InputFormat.YAML))
            .explained().stream()
            .map(error -> violation(file, error.getInstanceLocation() + " : " + error.getMessage())).toList();
      return Stream.concat(schemaFindings.stream(), references(file, root));
   }

   private static Stream<CheckFinding> references(ProposedFile file, JsonNode root) {
      List<CheckFinding> findings = new ArrayList<>();
      Set<String> workflowIds = new HashSet<>();
      elements(root.path("workflows")).forEach(workflow -> {
         String workflowId = workflow.path("workflowId").asText();
         if (!workflowIds.add(workflowId)) {
            findings.add(violation(file, "/workflows : workflowId " + workflowId + " is not unique"));
         }
         Map<String, Set<String>> outputs = new HashMap<>();
         elements(workflow.path("steps")).forEach(step -> {
            String stepId = step.path("stepId").asText();
            references(step)
                  .filter(reference -> !outputs.getOrDefault(reference.group(1), Set.of()).contains(reference.group(2)))
                  .forEach(reference -> findings.add(violation(file, "/workflows/" + workflowId + "/" + stepId + " : "
                        + reference.group() + " names no output of an earlier step")));
            if (outputs.containsKey(stepId)) {
               findings.add(violation(file, "/workflows/" + workflowId + " : stepId " + stepId + " is not unique"));
            }
            Set<String> names = new HashSet<>();
            step.path("outputs").fieldNames().forEachRemaining(names::add);
            outputs.putIfAbsent(stepId, names);
         });
      });
      return findings.stream();
   }

   private static Stream<MatchResult> references(JsonNode step) {
      return elements(step.path("parameters")).map(parameter -> parameter.path("value")).filter(JsonNode::isTextual)
            .flatMap(value -> STEP_OUTPUT.matcher(value.asText()).results());
   }

   private static Stream<JsonNode> elements(JsonNode sequence) {
      return StreamSupport.stream(sequence.spliterator(), false);
   }

   private static CheckFinding violation(ProposedFile file, String detail) {
      return new CheckFinding(FindingReason.SCHEMA_VIOLATION, file.path(), detail);
   }

   private static String resource() {
      try (InputStream stream = ArazzoSchemaCheck.class.getClassLoader().getResourceAsStream(SCHEMA_RESOURCE)) {
         return new String(stream.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
