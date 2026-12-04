package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the transitions of the lifecycles of this
 * contract covered on those possible, for this team space (E3.5).
 */
public record ReportTransitionCoverage(TeamSpaceId teamSpaceId, ContractDocument contract) {
}
