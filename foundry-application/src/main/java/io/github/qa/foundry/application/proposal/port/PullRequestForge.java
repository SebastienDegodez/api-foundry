package io.github.qa.foundry.application.proposal.port;

import io.github.qa.foundry.domain.proposal.PullRequestDelivery;

/**
 * Gateway to the forge a pull request is opened on (E1.5): « Open this pull
 * request: these files in one commit on a new branch from this base, with this
 * title and body. »
 */
public interface PullRequestForge {
   OpenedPullRequest open(PullRequestDelivery delivery);
}
