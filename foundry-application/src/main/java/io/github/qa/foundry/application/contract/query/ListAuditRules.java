package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the audit rules of this team space's ruleset, with their levels
 * (E1.18).
 */
public record ListAuditRules(TeamSpaceId teamSpaceId) {
}
