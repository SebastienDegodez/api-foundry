package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Query: how the team's Gherkin scenarios link to the operations of a contract,
 * which mapping references are orphans and which scenarios are not covered
 * (E1.3).
 */
public record TraceScenarios(TeamSpaceId teamSpaceId, ContractDocument contract, List<FeatureDocument> features) {
   public TraceScenarios {
      features = List.copyOf(features);
   }
}
