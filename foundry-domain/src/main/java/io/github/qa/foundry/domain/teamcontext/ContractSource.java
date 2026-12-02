package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.RepositoryName;

/**
 * Where a team space's contracts live: a repository and its contract files
 * (E5.6, E1.1).
 */
public record ContractSource(RepositoryName repository, ContractFilePattern files) {
}
