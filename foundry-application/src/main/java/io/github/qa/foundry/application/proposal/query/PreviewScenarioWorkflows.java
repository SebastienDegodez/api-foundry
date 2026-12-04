package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Query: the Arazzo workflows of these feature documents on this contract, each
 * built one with its file, digest and the checks of E1.10 (E3.3).
 */
public record PreviewScenarioWorkflows(TeamSpaceId teamSpaceId, ContractDocument contract,
      List<FeatureDocument> features) {
   public PreviewScenarioWorkflows {
      features = List.copyOf(features);
   }
}
