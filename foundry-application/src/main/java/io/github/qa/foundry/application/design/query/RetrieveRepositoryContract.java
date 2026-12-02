package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.design.ContractLocation;

/** Query: the contract file at this location of a git repository (E1.1). */
public record RetrieveRepositoryContract(ContractLocation location) {
}
