package io.github.qa.foundry.infrastructure.arazzo;

import com.fasterxml.jackson.core.JacksonException;
import com.fasterxml.jackson.core.StreamReadConstraints;
import com.fasterxml.jackson.core.StreamReadFeature;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.dataformat.yaml.YAMLFactory;
import io.github.qa.foundry.application.design.port.ArazzoNotReadable;
import io.github.qa.foundry.application.design.port.ArazzoReader;
import io.github.qa.foundry.domain.design.ArazzoDocument;
import io.github.qa.foundry.domain.design.WrittenCall;
import io.github.qa.foundry.domain.design.WrittenExchange;
import io.github.qa.foundry.domain.design.WrittenOperation;
import io.github.qa.foundry.domain.design.WrittenResults;
import io.github.qa.foundry.domain.design.WrittenStep;
import io.github.qa.foundry.domain.design.WrittenWorkflow;
import io.github.qa.foundry.domain.design.WrittenWorkflows;
import io.github.qa.foundry.infrastructure.checks.ArazzoValidation;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.stream.Stream;
import java.util.stream.StreamSupport;
import org.yaml.snakeyaml.LoaderOptions;

/**
 * Reads an existing Arazzo document with Jackson YAML (Anti-Corruption Layer,
 * E3.8; JSON is YAML): no Jackson type leaves it. The document is untrusted
 * (§11 Données): at most {@value #LARGEST} characters, {@value #DEEPEST} levels
 * deep and {@value #MOST_ALIASES} aliases, a mapping, passing the
 * {@code arazzo-1.1} check; otherwise {@link ArazzoNotReadable} with its first
 * {@value #MOST_FINDINGS} findings. Nothing it references is fetched: the
 * {@code url} of its source descriptions, a {@code $ref} and a parameter given
 * by {@code reference} are not read. Of each step: its {@code stepId}, its
 * {@code operationId} or {@code operationPath}, at most {@value #MOST_ENTRIES}
 * parameters (name and value), outputs and success criteria, a text over
 * {@value #LONGEST} characters not read.
 */
public final class JacksonArazzoReader implements ArazzoReader {
   static final int LARGEST = 1_048_576;
   static final int DEEPEST = 32;
   static final int MOST_ALIASES = 10;
   static final int MOST_FINDINGS = 5;
   static final int MOST_ENTRIES = 20;
   static final int LONGEST = 300;
   private static final int LONGEST_FINDING = 200;

   private final ObjectMapper yaml = new ObjectMapper(bounded());
   private final ArazzoValidation validation = new ArazzoValidation();

   @Override
   public WrittenWorkflows read(ArazzoDocument document) {
      String content = document.content();
      if (content.length() > LARGEST) {
         throw refused(document, List.of("larger than 1 MiB"));
      }
      JsonNode root = tree(document);
      List<String> findings = validation.findings(content);
      if (!findings.isEmpty()) {
         throw refused(document, findings);
      }
      return new WrittenWorkflows(elements(root.path("workflows")).map(JacksonArazzoReader::workflow).toList());
   }

   private JsonNode tree(ArazzoDocument document) {
      try {
         JsonNode root = yaml.readTree(document.content());
         if (root == null || !root.isObject()) {
            throw refused(document, List.of("not a mapping"));
         }
         return root;
      } catch (JacksonException unreadable) {
         throw refused(document, List.of("not YAML or JSON, or deeper than " + DEEPEST + " levels"));
      }
   }

   private static WrittenWorkflow workflow(JsonNode workflow) {
      return new WrittenWorkflow(text(workflow.path("workflowId")).orElse(""),
            elements(workflow.path("steps")).map(JacksonArazzoReader::step).toList());
   }

   private static WrittenStep step(JsonNode step) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      elements(step.path("parameters")).limit(MOST_ENTRIES).forEach(parameter -> text(parameter.path("name"))
            .ifPresent(name -> text(parameter.path("value")).ifPresent(value -> parameters.put(name, value))));
      SequencedMap<String, String> outputs = new LinkedHashMap<>();
      step.path("outputs").properties().stream().limit(MOST_ENTRIES)
            .forEach(output -> text(output.getValue()).ifPresent(value -> outputs.put(output.getKey(), value)));
      List<String> criteria = elements(step.path("successCriteria")).limit(MOST_ENTRIES)
            .flatMap(criterion -> text(criterion.path("condition")).stream()).toList();
      return new WrittenStep(text(step.path("stepId")).orElse(""),
            new WrittenCall(new WrittenOperation(text(step.path("operationId")), text(step.path("operationPath"))),
                  new WrittenExchange(parameters, new WrittenResults(outputs, criteria))));
   }

   /** A text of at most {@value #LONGEST} characters; none otherwise. */
   private static Optional<String> text(JsonNode node) {
      return Optional.of(node).filter(JsonNode::isTextual).map(JsonNode::asText)
            .filter(value -> value.length() <= LONGEST);
   }

   private static Stream<JsonNode> elements(JsonNode sequence) {
      return sequence.isArray() ? StreamSupport.stream(sequence.spliterator(), false) : Stream.empty();
   }

   private static ArazzoNotReadable refused(ArazzoDocument document, List<String> findings) {
      return new ArazzoNotReadable(document.name(), findings.stream().limit(MOST_FINDINGS)
            .map(finding -> finding.substring(0, Math.min(LONGEST_FINDING, finding.length()))).toList());
   }

   private static YAMLFactory bounded() {
      LoaderOptions options = new LoaderOptions();
      options.setMaxAliasesForCollections(MOST_ALIASES);
      options.setAllowRecursiveKeys(false);
      options.setNestingDepthLimit(DEEPEST);
      options.setCodePointLimit(LARGEST * 2);
      YAMLFactory factory = YAMLFactory.builder().loaderOptions(options)
            .streamReadConstraints(StreamReadConstraints.builder().maxNestingDepth(DEEPEST).build()).build();
      factory.enable(StreamReadFeature.STRICT_DUPLICATE_DETECTION.mappedFeature());
      return factory;
   }
}
