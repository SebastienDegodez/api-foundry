package io.github.qa.foundry.application.design;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.query.ScenarioLinks;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.domain.design.ContractOperation;
import io.github.qa.foundry.domain.design.ContractOperations;
import io.github.qa.foundry.domain.design.ContractPaths;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.LinkOrigin;
import io.github.qa.foundry.domain.design.OperationSpec;
import io.github.qa.foundry.domain.design.ParameterSpecs;
import io.github.qa.foundry.domain.design.RequestSpec;
import io.github.qa.foundry.domain.design.ResponseSpecs;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.domain.design.ScenarioRows;
import io.github.qa.foundry.domain.design.UnresolvedReferences;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMapping;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;

/**
 * The team's mappings as Test design reads them (story #18): a reference the
 * team wrote without {@code feature#scenario} names no scenario, links nothing
 * and leaves the other references working.
 */
class ScenarioLinksTest {
   private static final TeamSpaceId TEAM = new TeamSpaceId("qa-team");
   private static final OperationKey ORDER = new OperationKey("POST /orders");
   private static final String FEATURE = "features/pastry.feature";

   @Test
   void aReferenceWrittenWithoutFeatureAndScenarioLinksNothingAndTheOthersStillLink() {
      Scenario ordering = Scenario.of(FEATURE, "Commander un éclair", List.of(), List.of(), ScenarioRows.none());
      ScenarioLinks links = new ScenarioLinks(
            new RetrieveGherkinMappingsHandler(teamSpace -> new GherkinMappings(
                  List.of(new GherkinMapping("commander-un-eclair", ORDER), new GherkinMapping(FEATURE + "#", ORDER),
                        new GherkinMapping(FEATURE + "#commander-un-eclair", ORDER)),
                  List.of())),
            feature -> List.of(ordering));

      ScenarioCoverage coverage = links.of(TEAM, contract(),
            List.of(new FeatureDocument(FEATURE, "Feature: Pâtisseries")));

      assertEquals(List.of(LinkOrigin.REFERENCE), coverage.links().stream().map(link -> link.origin()).toList());
      assertEquals(List.of(), coverage.orphanReferences());
      assertEquals(List.of(), coverage.uncoveredScenarios());
   }

   private static RestContract contract() {
      return new RestContract(ApiIdentity.of("Pastry Orders", "1.0"),
            new ContractPaths(
                  new ContractOperations(List.of(new ContractOperation(ORDER, new OperationSpec(
                        new RequestSpec(ParameterSpecs.none(), Optional.empty()), new ResponseSpecs(List.of()))))),
                  new UnresolvedReferences(List.of())));
   }
}
