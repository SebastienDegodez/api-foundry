package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.domain.design.ScenarioReference;
import java.util.List;

/**
 * A proposal generated from Gherkin scenarios as JSON: the proposal under
 * review and the coverage of the scenarios (E1.3).
 */
public record ScenarioProposalView(ProposalView proposal, CoverageView coverage) {

   /**
    * The links of the scenarios, the orphan references and the uncovered
    * scenarios, each written {@code file#name}.
    */
   public record CoverageView(List<LinkView> links, List<String> orphanReferences, List<String> uncoveredScenarios) {
      static CoverageView of(ScenarioCoverage coverage) {
         return new CoverageView(
               coverage.links().stream()
                     .map(link -> new LinkView(link.scenario().reference().text(), link.operation().value(),
                           link.origin().text()))
                     .toList(),
               texts(coverage.orphanReferences()), texts(coverage.uncoveredScenarios()));
      }

      private static List<String> texts(List<ScenarioReference> references) {
         return references.stream().map(ScenarioReference::text).toList();
      }
   }

   /** A scenario, the operation it is linked to and the origin of the link. */
   public record LinkView(String scenario, String operation, String origin) {
   }
}
