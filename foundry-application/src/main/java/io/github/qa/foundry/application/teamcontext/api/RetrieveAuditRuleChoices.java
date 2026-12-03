package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query of the open host service: the audit rule choices of this team space
 * (E1.18), from its own {@code .foundry/rules/audit.yaml}.
 */
public record RetrieveAuditRuleChoices(TeamSpaceId teamSpaceId) {
}
