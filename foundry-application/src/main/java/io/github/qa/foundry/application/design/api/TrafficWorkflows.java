package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.UnreadView;
import java.util.List;

/**
 * Published read model: the workflow of each journey the traffic correlates,
 * built or not, and what was not read (E3.1, §14 H9). Only operations, names,
 * runtime expressions and counts: no value of the traffic (§11 Données).
 * Evolution rule: additions only.
 */
public record TrafficWorkflows(List<TrafficWorkflowView> workflows, List<UnreadView> unread) {
   public TrafficWorkflows {
      workflows = List.copyOf(workflows);
      unread = List.copyOf(unread);
   }

   /** The workflow of one journey and how the traffic gives it. */
   public record TrafficWorkflowView(ScenarioWorkflowView workflow, JourneyView journey) {
   }

   /**
    * How a journey was observed: the header that correlates it, or
    * {@code trace_id}, whether it needs review (no session of its workflow carries
    * the header), the sessions that follow its workflow, those of them only
    * {@code trace_id} correlates, and its other sequences.
    */
   public record JourneyView(String correlation, boolean review, int sessions, int traceSessions,
         List<VariantView> variants) {
      public JourneyView {
         variants = List.copyOf(variants);
      }
   }

   /**
    * Another sequence of a journey: its operations, the sessions that follow it
    * and those of them only {@code trace_id} correlates.
    */
   public record VariantView(List<String> operations, int sessions, int traceSessions) {
      public VariantView {
         operations = List.copyOf(operations);
      }
   }
}
