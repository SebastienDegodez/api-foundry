package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: what one attached feature file gives against the chosen contract,
 * before it is sent with a generation (E1.3, PRD §19 Générer zone 5).
 */
public record CheckScenarioFile(TeamSpaceId teamSpaceId, ContractDocument contract, FeatureDocument feature) {
}
