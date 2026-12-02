package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.application.teamcontext.api.MappedScenarios;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappings;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.RestContract;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import io.github.qa.foundry.domain.design.ScenarioLinker;
import io.github.qa.foundry.domain.design.ScenarioMappings;
import io.github.qa.foundry.domain.design.ScenarioReference;
import io.github.qa.foundry.domain.design.StepPattern;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Links the scenarios of the team's feature documents to the operations of a
 * contract (E1.3): reads the scenarios, asks Team context for the team's
 * mappings and translates them into Test design's own {@link ScenarioMappings}
 * (Anti-Corruption Layer), then lets the {@link ScenarioLinker} decide. A
 * reference written without {@code feature#scenario} names no scenario and
 * links nothing.
 */
public final class ScenarioLinks {
   private final RetrieveGherkinMappingsHandler retrieveMappings;
   private final ScenarioReader scenarioReader;
   private final ScenarioLinker linker = new ScenarioLinker();

   public ScenarioLinks(RetrieveGherkinMappingsHandler retrieveMappings, ScenarioReader scenarioReader) {
      this.retrieveMappings = retrieveMappings;
      this.scenarioReader = scenarioReader;
   }

   public ScenarioCoverage of(TeamSpaceId teamSpaceId, RestContract contract, List<FeatureDocument> features) {
      MappedScenarios mapped = retrieveMappings.handle(new RetrieveGherkinMappings(teamSpaceId));
      ScenarioMappings mappings = new ScenarioMappings(
            mapped.references().stream()
                  .flatMap(mapping -> ScenarioReference.parsed(mapping.source()).stream()
                        .map(reference -> new ScenarioMappings.ReferenceMapping(reference, mapping.operation())))
                  .toList(),
            mapped.patterns().stream()
                  .map(mapping -> new ScenarioMappings.PatternMapping(new StepPattern(mapping.source()),
                        mapping.operation()))
                  .toList());
      return linker.link(features.stream().flatMap(feature -> scenarioReader.read(feature).stream()).toList(), mappings,
            contract.operationKeys());
   }
}
