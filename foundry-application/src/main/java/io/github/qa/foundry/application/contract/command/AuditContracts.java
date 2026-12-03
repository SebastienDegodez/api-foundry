package io.github.qa.foundry.application.contract.command;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Command: audit every contract of this team space (E1.9). */
public record AuditContracts(TeamSpaceId teamSpaceId) {
}
