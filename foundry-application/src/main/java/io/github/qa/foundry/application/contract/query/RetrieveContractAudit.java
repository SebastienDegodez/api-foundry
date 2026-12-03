package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the last audit of one contract of this team space, by its key
 * ({@code microcks:Order API-1.3.yaml}) (E1.9, E1.19).
 */
public record RetrieveContractAudit(TeamSpaceId teamSpaceId, String contract) {
}
