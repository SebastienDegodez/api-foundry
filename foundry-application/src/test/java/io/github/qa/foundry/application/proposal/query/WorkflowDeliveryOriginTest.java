package io.github.qa.foundry.application.proposal.query;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.util.List;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;

/**
 * The pull request text of a workflow names what it is really built from
 * (E3.3): a Gherkin scenario, a resource lifecycle or correlated traffic.
 */
class WorkflowDeliveryOriginTest {
   @Test
   void thePullRequestTextNamesWhatTheWorkflowIsBuiltFrom() {
      assertEquals(List.of("a Gherkin scenario", "a resource lifecycle", "correlated traffic"),
            Stream.of("gherkin", "state-transitions", "traffic").map(WorkflowDelivery::origin).toList());
   }
}
