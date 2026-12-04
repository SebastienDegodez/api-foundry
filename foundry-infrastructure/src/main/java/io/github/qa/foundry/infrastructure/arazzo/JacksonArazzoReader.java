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
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;
import java.util.stream.StreamSupport;
import org.yaml.snakeyaml.LoaderOptions;

/**
 * Reads an existing Arazzo document with Jackson YAML (Anti-Corruption Layer,
 * E3.8; JSON is YAML): no Jackson type leaves it. The document is untrusted
 * (§11 Données): at most {@value #LARGEST} characters, {@value #DEEPEST} levels
 * deep, at most {@value #MOST_ALIASES} aliases of a mapping or a sequence (an
 * alias of a scalar is not counted, it cannot inflate the tree), a mapping,
 * passing the {@code arazzo-1.1} check; otherwise {@link ArazzoNotReadable}
 * with its first {@value #MOST_FINDINGS} findings. Nothing it references is
 * fetched: the {@code url} of its source descriptions, a {@code $ref} and a
 * parameter given by {@code reference} are not read. Of each step: its
 * {@code stepId}, its {@code operationId} or {@code operationPath}, at most
 * {@value #MOST_ENTRIES} parameters (name and value, a number or a boolean read
 * as its text), outputs and success criteria, a text over {@value #LONGEST}
 * characters not read. The contract is the document's only source description,
 * else its first {@code openapi} one: a step that names another
 * ({@code $sourceDescriptions.payments.pay}) names no operation.
 */
public final class JacksonArazzoReader implements ArazzoReader {
   static final int LARGEST = 1_048_576;
   static final int DEEPEST = 32;
   static final int MOST_ALIASES = 10;
   static final int MOST_FINDINGS = 5;
   static final int MOST_ENTRIES = 20;
   static final int LONGEST = 300;
   private static final int LONGEST_FINDING = 200;
   private static final Pattern SOURCE = Pattern.compile("^\\{?\\$sourceDescriptions\\.([A-Za-z0-9_\\-]+)\\.");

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
      Optional<String> contract = contract(root.path("sourceDescriptions"));
      return new WrittenWorkflows(
            elements(root.path("workflows")).map(workflow -> workflow(workflow, contract)).toList());
   }

   /** The name of the source description the contract stands for. */
   private static Optional<String> contract(JsonNode sources) {
      List<JsonNode> all = elements(sources).toList();
      return all.stream().filter(source -> all.size() == 1 || "openapi".equals(source.path("type").asText("openapi")))
            .findFirst().flatMap(source -> text(source.path("name")));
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

   private static WrittenWorkflow workflow(JsonNode workflow, Optional<String> contract) {
      return new WrittenWorkflow(text(workflow.path("workflowId")).orElse(""),
            elements(workflow.path("steps")).map(step -> step(step, contract)).toList());
   }

   private static WrittenStep step(JsonNode step, Optional<String> contract) {
      SequencedMap<String, String> parameters = new LinkedHashMap<>();
      elements(step.path("parameters")).limit(MOST_ENTRIES).forEach(parameter -> text(parameter.path("name"))
            .ifPresent(name -> scalar(parameter.path("value")).ifPresent(value -> parameters.put(name, value))));
      SequencedMap<String, String> outputs = new LinkedHashMap<>();
      step.path("outputs").properties().stream().limit(MOST_ENTRIES)
            .forEach(output -> text(output.getValue()).ifPresent(value -> outputs.put(output.getKey(), value)));
      List<String> criteria = elements(step.path("successCriteria")).limit(MOST_ENTRIES)
            .flatMap(criterion -> text(criterion.path("condition")).stream()).toList();
      return new WrittenStep(text(step.path("stepId")).orElse(""), new WrittenCall(operation(step, contract),
            new WrittenExchange(parameters, new WrittenResults(outputs, criteria))));
   }

   /**
    * The operation the step names, none when it names it in another source
    * description than the contract's.
    */
   private static WrittenOperation operation(JsonNode step, Optional<String> contract) {
      Optional<String> identifier = text(step.path("operationId"));
      Optional<String> path = text(step.path("operationPath"));
      boolean elsewhere = Stream.concat(identifier.stream(), path.stream()).map(written -> SOURCE.matcher(written))
            .filter(Matcher::find).anyMatch(named -> contract.filter(named.group(1)::equals).isEmpty());
      if (elsewhere) {
         return new WrittenOperation(Optional.empty(), Optional.empty());
      }
      return new WrittenOperation(identifier, path);
   }

   /**
    * A text, a number or a boolean, as text of at most {@value #LONGEST}
    * characters.
    */
   private static Optional<String> scalar(JsonNode node) {
      return Optional.of(node).filter(value -> value.isNumber() || value.isBoolean()).map(JsonNode::asText)
            .or(() -> text(node));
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
