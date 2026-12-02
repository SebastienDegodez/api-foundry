package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.shared.BranchName;
import java.net.URI;

/** Read model: the pull request a forge opened, its address and its branch. */
public record OpenedPullRequest(URI address, BranchName branch) {
}
