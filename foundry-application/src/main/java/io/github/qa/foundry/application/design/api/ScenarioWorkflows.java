package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published read model: the workflow of each scenario, built or not, and what
 * was not read (E3.1 to E3.4). Evolution rule: additions only.
 */
public record ScenarioWorkflows(List<ScenarioWorkflowView> workflows, List<UnreadView> unread,
      List<DeducedLinkView> deducedLinks) {
   public ScenarioWorkflows {
      workflows = List.copyOf(workflows);
      unread = List.copyOf(unread);
      deducedLinks = List.copyOf(deducedLinks);
   }

   /**
    * The workflow of one scenario: its reference, name and feature, its id,
    * whether it is built (every step grounded), its file and document when it is,
    * and its steps; what it is built from: {@code gherkin} (a scenario),
    * {@code state-transitions} (a path of a lifecycle, E3.5) or {@code traffic} (a
    * journey of correlated traffic, E3.1).
    */
   public record ScenarioWorkflowView(String scenario, String name, String feature, String workflowId, boolean built,
         String file, List<WorkflowStepView> steps, String document, String builtFrom) {
      public ScenarioWorkflowView {
         steps = List.copyOf(steps);
      }
   }

   /**
    * One step, in scenario order from 1: its text, and either its step id,
    * operation, example, chained inputs, outputs and success criteria, or its flag
    * and what the flag names.
    */
   public record WorkflowStepView(int position, String text, String stepId, String operation, String example,
         List<StepInputView> inputs, List<StepOutputView> outputs, List<String> criteria, String flag, String detail) {
      public WorkflowStepView {
         inputs = List.copyOf(inputs);
         outputs = List.copyOf(outputs);
         criteria = List.copyOf(criteria);
      }
   }

   /**
    * A parameter of a step fed by the output of an earlier step, and the origin of
    * the link that feeds it: {@code contract}, {@code dictionary} or
    * {@code location} (E3.4).
    */
   public record StepInputView(String parameter, String in, String fromStep, String output, String origin) {
   }

   /** An output of a step, its runtime expression and the origin of its link. */
   public record StepOutputView(String name, String expression, String origin) {
   }

   /**
    * A link deduced from the {@code Location} header the traffic shows that a
    * built workflow chains (E3.4, E3.7): the operation whose response gives it and
    * the status of that response, the operation it leads to and its
    * {@code operationId} (empty when it has no plain one), the value of each
    * parameter and how many observed calls it is deduced from.
    */
   public record DeducedLinkView(String operation, String status, String target, String targetId,
         List<LinkParameterView> parameters, int calls) {
      public DeducedLinkView {
         parameters = List.copyOf(parameters);
      }
   }

   /** A parameter of a link and its runtime expression. */
   public record LinkParameterView(String name, String expression) {
   }

   /**
    * What was not read, by kind ({@code feature}, {@code scenario},
    * {@code pattern}, {@code match}, {@code capture}).
    */
   public record UnreadView(String kind, int count) {
   }
}
