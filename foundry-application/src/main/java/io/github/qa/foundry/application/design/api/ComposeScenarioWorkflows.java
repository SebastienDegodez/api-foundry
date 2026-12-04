package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Query of the open host service: the Arazzo workflow of each Gherkin scenario
 * of these feature documents on this contract (E3.1 to E3.4). The feature
 * documents are only read.
 */
public record ComposeScenarioWorkflows(TeamSpaceId teamSpaceId, ContractDocument contract,
      List<FeatureDocument> features) {
   public ComposeScenarioWorkflows {
      features = List.copyOf(features);
   }
}
