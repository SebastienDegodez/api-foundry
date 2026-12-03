package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.RepositoryName;

/**
 * Published language: the repository of a team space's contracts and the
 * pattern its contract files match (E5.6), shared-kernel types only.
 */
public record DeclaredContractFiles(RepositoryName repository, ContractFilePattern files) {
}
