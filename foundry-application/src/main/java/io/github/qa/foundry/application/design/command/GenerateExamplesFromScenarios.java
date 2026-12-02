package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Command: design the examples the team's Gherkin scenarios produce for a
 * contract and submit them for review (E1.3, E1.5, PRD §9 rank 2). The feature
 * documents are only read.
 */
public record GenerateExamplesFromScenarios(String proposalId, TeamSpaceId teamSpaceId, ContractDocument contract,
      List<FeatureDocument> features) {
   public GenerateExamplesFromScenarios {
      features = List.copyOf(features);
   }
}
