package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.CorrelationView;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the Arazzo workflows of the journeys the team space's traffic
 * correlates, on this contract, each built one with its file, digest and the
 * checks of E1.10 (E3.1, E3.3).
 */
public record PreviewTrafficWorkflows(TeamSpaceId teamSpaceId, ContractDocument contract, CorrelationView correlation) {
}
