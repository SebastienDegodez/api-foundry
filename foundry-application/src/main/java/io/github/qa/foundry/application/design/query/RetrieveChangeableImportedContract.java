package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the contract of an API Microcks imported, for a team space that
 * proposes to change it (a generation from scenarios, E1.3, E1.1), under the
 * API ownership rule (§11 Isolation).
 */
public record RetrieveChangeableImportedContract(TeamSpaceId teamSpaceId, ApiIdentity api) {
}
