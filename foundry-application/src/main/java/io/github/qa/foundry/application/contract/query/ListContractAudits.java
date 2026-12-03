package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: the audited contracts of this team space (E1.9). */
public record ListContractAudits(TeamSpaceId teamSpaceId) {
}
