package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * What the producer reports about a proposal as a whole: a reason
 * ({@code UnusedDictionary}) and its parameters ({@code vat-numbers.yaml},
 * {@code vatNumber}); the entry point picks the text.
 */
public record ProposalNote(String reason, List<String> parameters) {
   /** A scenario nothing links to an operation of the contract (E5.2). */
   public static final String UNCOVERED_SCENARIO = "UncoveredScenario";
   /** A linked scenario that gives no example (E1.3, E5.2). */
   public static final String SCENARIO_WITHOUT_EXAMPLE = "ScenarioWithoutExample";

   public ProposalNote {
      parameters = List.copyOf(parameters);
   }
}
