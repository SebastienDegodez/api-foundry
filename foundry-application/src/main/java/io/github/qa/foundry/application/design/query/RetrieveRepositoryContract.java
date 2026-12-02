package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/**
 * Query: the contract file at this location of a git repository, for a person
 * of this team space (E1.1, §11 Isolation).
 */
public record RetrieveRepositoryContract(TeamSpaceId teamSpaceId, ContractLocation location) {
}
