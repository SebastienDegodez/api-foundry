package io.github.qa.foundry.application.design.command;

import java.util.List;

/**
 * What {@link GenerateArazzoExamples} gave each step of an existing Arazzo
 * (E3.8): the document's name, whether a proposal of new examples was
 * submitted, each workflow with its steps, and the workflows not read.
 */
public record ArazzoExamples(String file, boolean submitted, List<ArazzoWorkflowView> workflows, int unreadWorkflows) {
   public ArazzoExamples {
      workflows = List.copyOf(workflows);
   }

   /** A workflow of the document and what each of its steps is given. */
   public record ArazzoWorkflowView(String workflowId, List<ArazzoStepView> steps) {
      public ArazzoWorkflowView {
         steps = List.copyOf(steps);
      }
   }

   /**
    * A step: its rank from 1, its {@code stepId}, its operation
    * ({@code GET /orders/{orderId}}), its example's name and whether it is
    * {@code reused} or {@code designed}, the values it takes from the earlier
    * steps; or, flagged, its flag ({@code NoOperation}) and what the flag names.
    * The fields of the other case are empty.
    */
   public record ArazzoStepView(int position, String stepId, String operation, String example, String reuse,
         List<PropagatedView> values, String flag, String detail) {
      public ArazzoStepView {
         values = List.copyOf(values);
      }
   }

   /**
    * A parameter, the expression that feeds it
    * ({@code $steps.createOrder.outputs.orderId}) and the value it takes.
    */
   public record PropagatedView(String parameter, String expression, String value) {
   }
}
