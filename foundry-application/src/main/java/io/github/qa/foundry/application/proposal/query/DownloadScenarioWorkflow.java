package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Query: the Arazzo file of one scenario's workflow, as the person previewed it
 * ({@code previewed}: the digest of its document) (E3.3, E1.10).
 */
public record DownloadScenarioWorkflow(TeamSpaceId teamSpaceId, ContractDocument contract,
      List<FeatureDocument> features, String scenario, String previewed) {
   public DownloadScenarioWorkflow {
      features = List.copyOf(features);
   }
}
