package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The Arazzo 1.1 document of a built workflow (E3.3), as a generated document
 * tree: {@code arazzo}, {@code info}, the contract as its one OpenAPI source
 * description and the workflow with its steps. Only names, runtime expressions
 * and enumerated values are written, never an example's value nor a step's text
 * (§11 Données).
 */
public record WorkflowDocument(DocumentMapping mapping) {
   static final int LONGEST_TITLE = 120;
   private static final String VERSION = "1.1.0";
   private static final String WORKFLOW_VERSION = "1.0.0";

   public static WorkflowDocument of(ScenarioWorkflow workflow, WorkflowSource source) {
      return of(workflow, source, WorkflowMark.scenario(workflow));
   }

   /**
    * The document of a built workflow, its workflow marked with what it is built
    * from.
    */
   public static WorkflowDocument of(ScenarioWorkflow workflow, WorkflowSource source, WorkflowMark mark) {
      SequencedMap<String, DocumentNode> document = new LinkedHashMap<>();
      document.put("arazzo", new DocumentText(VERSION));
      document.put("info", mapping("title", new DocumentText(title(workflow.heading())), "version",
            new DocumentText(WORKFLOW_VERSION)));
      document.put("sourceDescriptions", new DocumentSequence(List.of(mapping("name", new DocumentText(source.name()),
            "url", new DocumentText(source.location()), "type", new DocumentText("openapi")))));
      document.put("workflows", new DocumentSequence(List.of(workflow(workflow, source, mark))));
      return new WorkflowDocument(new DocumentMapping(document));
   }

   private static String title(WorkflowHeading heading) {
      return Optional.of(heading.title().name()).map(String::strip)
            .filter(name -> SafeName.writable(name, LONGEST_TITLE)).orElse(heading.id().value());
   }

   private static DocumentMapping workflow(ScenarioWorkflow workflow, WorkflowSource source, WorkflowMark mark) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      entries.put("workflowId", new DocumentText(workflow.heading().id().value()));
      entries.put(mark.name(), new DocumentText(mark.value()));
      List<GroundedStep> steps = workflow.steps().steps().stream().map(ComposedStep::verdict)
            .filter(GroundedStep.class::isInstance).map(GroundedStep.class::cast).toList();
      entries.put("steps", new DocumentSequence(
            steps.stream().<DocumentNode>map(step -> step(step, workflow.steps(), source)).toList()));
      return new DocumentMapping(entries);
   }

   private static DocumentMapping step(GroundedStep step, WorkflowSteps steps, WorkflowSource source) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      WorkflowOperation operation = step.call().example().operation();
      entries.put("stepId", new DocumentText(step.call().id().value()));
      operation.identifier().filter(StepGrounding::plain).ifPresentOrElse(
            identifier -> entries.put("operationId", new DocumentText(identifier)),
            () -> entries.put("operationPath", new DocumentText(path(operation, source))));
      entries.put("x-foundry-example", new DocumentText(step.call().example().example().name()));
      List<ChainedInput> inputs = step.wiring().inputs().inputs();
      if (!inputs.isEmpty()) {
         entries
               .put("parameters",
                     new DocumentSequence(inputs.stream()
                           .<DocumentNode>map(input -> mapping("name", new DocumentText(input.parameter().name()), "in",
                                 new DocumentText(input.parameter().place().code()), "value", new DocumentText("$steps."
                                       + input.output().producer().value() + ".outputs." + input.output().name())))
                           .toList()));
      }
      entries.put("successCriteria", new DocumentSequence(step.wiring().criteria().conditions().stream()
            .<DocumentNode>map(condition -> mapping("condition", new DocumentText(condition))).toList()));
      SequencedMap<String, DocumentNode> outputs = new LinkedHashMap<>();
      steps.outputs(step.call().id())
            .forEach(output -> outputs.put(output.name(), new DocumentText(output.expression())));
      if (!outputs.isEmpty()) {
         entries.put("outputs", new DocumentMapping(outputs));
      }
      return new DocumentMapping(entries);
   }

   /**
    * {@code {$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get}.
    */
   private static String path(WorkflowOperation operation, WorkflowSource source) {
      String key = operation.key().value();
      int space = key.indexOf(' ');
      String escaped = key.substring(space + 1).replace("~", "~0").replace("/", "~1");
      return "{$sourceDescriptions." + source.name() + ".url}#/paths/" + escaped + "/"
            + key.substring(0, Math.max(space, 0)).toLowerCase(Locale.ROOT);
   }

   private static DocumentMapping mapping(Object... keysAndValues) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      for (int index = 0; index < keysAndValues.length; index += 2) {
         entries.put((String) keysAndValues[index], (DocumentNode) keysAndValues[index + 1]);
      }
      return new DocumentMapping(entries);
   }
}
