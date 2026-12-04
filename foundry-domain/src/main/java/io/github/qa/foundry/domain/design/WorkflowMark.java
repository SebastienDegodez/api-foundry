package io.github.qa.foundry.domain.design;

/**
 * The extension a workflow's document writes to say what it is built from:
 * {@code x-foundry-scenario} and a scenario's reference, or
 * {@code x-foundry-correlation} and the header, or {@code trace_id}, that
 * correlates a journey. Never a value of the traffic (§11 Données).
 */
public record WorkflowMark(String name, String value) {
   static final String TRACE = "trace_id";

   /** The mark of a scenario's workflow. */
   static WorkflowMark scenario(ScenarioWorkflow workflow) {
      return new WorkflowMark("x-foundry-scenario", workflow.heading().title().reference().text());
   }

   /** The mark of a journey's workflow, built by this rule. */
   public static WorkflowMark journey(Journey journey, CorrelationRule rule) {
      return new WorkflowMark("x-foundry-correlation", correlation(journey, rule));
   }

   /** The header that correlates the journey, or {@code trace_id}. */
   public static String correlation(Journey journey, CorrelationRule rule) {
      return journey.needsReview() ? TRACE : rule.header().name();
   }
}
