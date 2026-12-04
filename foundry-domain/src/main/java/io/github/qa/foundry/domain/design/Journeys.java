package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The journeys the traffic correlates, in the order their first session was
 * observed, and what was not read.
 */
public record Journeys(List<Journey> journeys, WorkflowOmissions omissions) {
   public Journeys {
      journeys = List.copyOf(journeys);
   }
}
