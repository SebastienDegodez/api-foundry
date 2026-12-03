package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.RepositoryBranch;
import java.util.Optional;

/**
 * Published language: one contract of a team space and, when it was read in the
 * team's repository, that repository and its branch (E1.9, E2.4).
 */
public record LocatedTeamContract(TeamContract contract, Optional<RepositoryBranch> branch) {
}
