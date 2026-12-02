package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.RepositoryBranch;

/**
 * The two branches of a pull request (E1.5): the base it is opened onto, in its
 * repository, and the head created for it.
 */
public record PullRequestBranches(RepositoryBranch base, BranchName head) {
}
