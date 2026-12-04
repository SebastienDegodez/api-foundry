package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published read model: the workflow of each scenario, built or not, and what
 * was not read (E3.1 to E3.4). Evolution rule: additions only.
 */
public record ScenarioWorkflows(List<ScenarioWorkflowView> workflows, List<UnreadView> unread) {
   public ScenarioWorkflows {
      workflows = List.copyOf(workflows);
      unread = List.copyOf(unread);
   }

   /**
    * The workflow of one scenario: its reference, name and feature, its id,
    * whether it is built (every step grounded), its file and document when it is,
    * and its steps.
    */
   public record ScenarioWorkflowView(String scenario, String name, String feature, String workflowId, boolean built,
         String file, List<WorkflowStepView> steps, String document) {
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

   /** A parameter of a step fed by the output of an earlier step. */
   public record StepInputView(String parameter, String in, String fromStep, String output) {
   }

   /** An output of a step and its runtime expression. */
   public record StepOutputView(String name, String expression) {
   }

   /**
    * What was not read, by kind ({@code feature}, {@code scenario},
    * {@code pattern}, {@code match}, {@code capture}).
    */
   public record UnreadView(String kind, int count) {
   }
}
