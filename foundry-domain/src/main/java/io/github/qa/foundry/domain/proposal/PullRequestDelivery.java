package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.RepositoryBranch;

/** What a forge receives to open a pull request (E1.5). */
public record PullRequestDelivery(RepositoryBranch base, ApprovedSnapshot snapshot) {
}
