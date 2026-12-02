package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.TeamSpaceId;

/** Query: the contract files a pattern finds on a branch (E5.6). */
public record FindRepositoryContracts(TeamSpaceId teamSpaceId, RepositoryBranch branch,
      ContractFilePattern contractFiles) {
}
