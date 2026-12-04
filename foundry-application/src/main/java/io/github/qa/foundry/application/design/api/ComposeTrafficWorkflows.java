package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the Arazzo workflows of the journeys the team
 * space's traffic correlates, on this contract (E3.1, E3.2, E3.4, §14 H9).
 */
public record ComposeTrafficWorkflows(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation) {
}
